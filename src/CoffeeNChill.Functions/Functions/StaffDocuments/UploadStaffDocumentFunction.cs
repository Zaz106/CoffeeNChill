using CoffeeNChill.Functions.DTOs.StaffDocuments;
using CoffeeNChill.Functions.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Net;

namespace CoffeeNChill.Functions.Functions.StaffDocuments;

public class UploadStaffDocumentFunction
{
    private const long MaxFileSize = 10 * 1024 * 1024;

    private static readonly Dictionary<string, string> AllowedFileTypes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            { ".pdf", "application/pdf" },
            { ".doc", "application/msword" },
            { ".docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document" }
        };

    private readonly IFileStorageService _fileStorageService;
    private readonly ILogger<UploadStaffDocumentFunction> _logger;

    public UploadStaffDocumentFunction(
        IFileStorageService fileStorageService,
        ILogger<UploadStaffDocumentFunction> logger)
    {
        _fileStorageService = fileStorageService;
        _logger = logger;
    }

    [Function("UploadStaffDocument")]
    public async Task<IActionResult> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "documents/upload")]
        HttpRequest req)
    {
        _logger.LogInformation("Staff document upload request received.");

        try
        {
            if (!req.HasFormContentType)
            {
                return new BadRequestObjectResult(new
                {
                    error = "The request must use multipart/form-data."
                });
            }

            var form = await req.ReadFormAsync();
            IFormFile? file = form.Files["file"];

            if (file is null)
            {
                return new BadRequestObjectResult(new
                {
                    error = "Please upload a file using the form-data field named 'file'."
                });
            }

            if (file.Length == 0)
            {
                return new BadRequestObjectResult(new
                {
                    error = "The uploaded file is empty."
                });
            }

            if (file.Length > MaxFileSize)
            {
                return new BadRequestObjectResult(new
                {
                    error = "The uploaded file exceeds the maximum allowed size of 10 MB."
                });
            }

            if (string.IsNullOrWhiteSpace(file.FileName))
            {
                return new BadRequestObjectResult(new
                {
                    error = "The uploaded file must have a valid file name."
                });
            }

            // The name becomes the blob name and a URL segment, so it must be a plain file name.
            if (file.FileName.Length > 150
                || file.FileName.StartsWith('.')
                || file.FileName.Any(c => c is '/' or '\\' || char.IsControl(c)))
            {
                return new BadRequestObjectResult(new
                {
                    error = "Invalid file name. It must not contain / or \\, control characters or a leading dot, and must be 150 characters or fewer."
                });
            }

            string extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!AllowedFileTypes.TryGetValue(extension, out string? expectedMimeType))
            {
                return new BadRequestObjectResult(new
                {
                    error = "Invalid file type. Only PDF, DOC and DOCX files are allowed."
                });
            }

            if (!string.Equals(file.ContentType, expectedMimeType, StringComparison.OrdinalIgnoreCase))
            {
                return new BadRequestObjectResult(new
                {
                    error = $"Invalid MIME type. A {extension} file must use content type '{expectedMimeType}'."
                });
            }

            var document = await _fileStorageService.UploadDocumentAsync(file);

            var responseDto = new StaffDocumentResponse
            {
                FileName = document.FileName,
                FileExtension = document.FileExtension,
                ContentType = document.ContentType,
                FileSize = document.FileSize,
                UploadedOn = document.UploadedOn,
                ContainerName = document.ContainerName
            };

            _logger.LogInformation(
                "Staff document {FileName} uploaded successfully. Size: {FileSize} bytes.",
                document.FileName,
                document.FileSize);

            return new OkObjectResult(responseDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error while uploading staff document.");

            return new ObjectResult(new
            {
                error = "An unexpected error occurred while uploading the document."
            })
            {
                StatusCode = (int)HttpStatusCode.InternalServerError
            };
        }
    }
}
