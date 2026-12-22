using CoffeeNChill.Functions.DTOs;
using CoffeeNChill.Functions.Interfaces;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Text.Json;

namespace CoffeeNChill.Functions.Functions;

public class UpdateMenuItemFunction
{
    private readonly ITableStorageService _tableStorageService;
    private readonly ILogger<UpdateMenuItemFunction> _logger;

    public UpdateMenuItemFunction(
        ITableStorageService tableStorageService,
        ILogger<UpdateMenuItemFunction> logger)
    {
        _tableStorageService = tableStorageService;
        _logger = logger;
    }

    [Function("UpdateMenuItem")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "menu/items/{category}/{sku}")]
        HttpRequestData req,
        string category,
        string sku)
    {
        try
        {
            var request = await JsonSerializer.DeserializeAsync<UpdateMenuItemRequest>(
                req.Body,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (request is null ||
                string.IsNullOrWhiteSpace(request.Name) ||
                request.Price < 0)
            {
                var badRequest = req.CreateResponse(HttpStatusCode.BadRequest);
                await badRequest.WriteStringAsync(
                    "Invalid request. Name is required and Price must be >= 0.");
                return badRequest;
            }

            var updatedMenuItem = await _tableStorageService.UpdateMenuItemAsync(
                category, sku, request);

            if (updatedMenuItem is null)
            {
                var notFound = req.CreateResponse(HttpStatusCode.NotFound);
                await notFound.WriteStringAsync("Menu item not found.");
                return notFound;
            }

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteAsJsonAsync(updatedMenuItem);
            return response;
        }
        catch (JsonException)
        {
            var badRequest = req.CreateResponse(HttpStatusCode.BadRequest);
            await badRequest.WriteStringAsync("Request body must contain valid JSON.");
            return badRequest;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating menu item.");
            var response = req.CreateResponse(HttpStatusCode.InternalServerError);
            await response.WriteStringAsync("An error occurred while updating the menu item.");
            return response;
        }
    }
}
