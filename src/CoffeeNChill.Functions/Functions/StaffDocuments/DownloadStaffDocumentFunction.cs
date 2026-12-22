using CoffeeNChill.Functions.Interfaces;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using System.Net;

namespace CoffeeNChill.Functions.Functions.StaffDocuments;

public class DownloadStaffDocumentFunction
{
    private readonly IFileStorageService _fileStorageService;
    private readonly ILogger<DownloadStaffDocumentFunction> _logger;

    public DownloadStaffDocumentFunction(
        IFileStorageService fileStorageService,
        ILogger<DownloadStaffDocumentFunction> logger)
    {
        _fileStorageService = fileStorageService;
        _logger = logger;
    }

    [Function("DownloadStaffDocument")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "documents/download/{fileName}")]
        HttpRequestData req,
        string fileName)
    {
        _logger.LogInformation("Retrieving staff document: {FileName}", fileName);

        try
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                var badRequest = req.CreateResponse(HttpStatusCode.BadRequest);
                await badRequest.WriteAsJsonAsync(new { message = "A file name is required." });
                return badRequest;
            }

            Stream? fileStream = await _fileStorageService.DownloadDocumentAsync(fileName);

            if (fileStream is null)
            {
                _logger.LogWarning("Staff document not found: {FileName}", fileName);

                var notFound = req.CreateResponse(HttpStatusCode.NotFound);
                await notFound.WriteAsJsonAsync(new { message = "The requested document was not found." });
                return notFound;
            }

            var response = req.CreateResponse(HttpStatusCode.OK);
            response.Headers.Add("Content-Type", GetContentType(fileName));
            response.Headers.Add("Content-Disposition", BuildContentDisposition(fileName));

            await fileStream.CopyToAsync(response.Body);
            await fileStream.DisposeAsync();

            _logger.LogInformation("Staff document retrieved successfully: {FileName}", fileName);
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving staff document: {FileName}", fileName);

            var errorResponse = req.CreateResponse(HttpStatusCode.InternalServerError);
            await errorResponse.WriteAsJsonAsync(new
            {
                message = "An unexpected error occurred while retrieving the document."
            });

            return errorResponse;
        }
    }

    /// <summary>
    /// Builds a header that is valid for any file name: an ASCII-only <c>filename</c> fallback plus the
    /// RFC 5987 <c>filename*</c> form carrying the real (possibly non-ASCII) name.
    /// </summary>
    private static string BuildContentDisposition(string fileName)
    {
        string fallback = new string(fileName
            .Select(c => c is >= ' ' and <= '~' && c != '"' && c != '\\' && c != '%' ? c : '_')
            .ToArray());

        return $"attachment; filename=\"{fallback}\"; filename*=UTF-8''{Uri.EscapeDataString(fileName)}";
    }

    private static string GetContentType(string fileName)
    {
        string extension = Path.GetExtension(fileName).ToLowerInvariant();

        return extension switch
        {
            ".pdf" => "application/pdf",
            ".doc" => "application/msword",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".xls" => "application/vnd.ms-excel",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".txt" => "text/plain",
            ".csv" => "text/csv",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            _ => "application/octet-stream"
        };
    }
}
