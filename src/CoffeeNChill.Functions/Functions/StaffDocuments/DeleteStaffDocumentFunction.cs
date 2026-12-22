using CoffeeNChill.Functions.Interfaces;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using System.Net;

namespace CoffeeNChill.Functions.Functions.StaffDocuments;

public class DeleteStaffDocumentFunction
{
    private readonly IFileStorageService _fileStorageService;
    private readonly ILogger<DeleteStaffDocumentFunction> _logger;

    public DeleteStaffDocumentFunction(
        IFileStorageService fileStorageService,
        ILogger<DeleteStaffDocumentFunction> logger)
    {
        _fileStorageService = fileStorageService;
        _logger = logger;
    }

    [Function("DeleteStaffDocument")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "documents/{fileName}")]
        HttpRequestData req,
        string fileName)
    {
        _logger.LogInformation("Deleting staff document: {FileName}", fileName);

        try
        {
            bool deleted = await _fileStorageService.DeleteDocumentAsync(fileName);

            if (!deleted)
            {
                var notFound = req.CreateResponse(HttpStatusCode.NotFound);
                await notFound.WriteAsJsonAsync(new { message = "The requested document was not found." });
                return notFound;
            }

            return req.CreateResponse(HttpStatusCode.NoContent);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting staff document: {FileName}", fileName);

            var response = req.CreateResponse(HttpStatusCode.InternalServerError);
            await response.WriteAsJsonAsync(new
            {
                message = "An unexpected error occurred while deleting the document."
            });

            return response;
        }
    }
}
