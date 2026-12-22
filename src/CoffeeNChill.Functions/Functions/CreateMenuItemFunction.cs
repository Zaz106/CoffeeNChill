using CoffeeNChill.Functions.DTOs;
using CoffeeNChill.Functions.Interfaces;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Text.Json;

namespace CoffeeNChill.Functions.Functions;

public class CreateMenuItemFunction
{
    private readonly ITableStorageService _tableStorageService;
    private readonly ILogger<CreateMenuItemFunction> _logger;

    public CreateMenuItemFunction(
        ITableStorageService tableStorageService,
        ILogger<CreateMenuItemFunction> logger)
    {
        _tableStorageService = tableStorageService;
        _logger = logger;
    }

    [Function("CreateMenuItem")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "menu")]
        HttpRequestData req)
    {
        try
        {
            var request = await JsonSerializer.DeserializeAsync<CreateMenuItemRequest>(
                req.Body,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (request is null ||
                string.IsNullOrWhiteSpace(request.Category) ||
                string.IsNullOrWhiteSpace(request.SKU) ||
                string.IsNullOrWhiteSpace(request.Name) ||
                request.Price < 0)
            {
                var badRequest = req.CreateResponse(HttpStatusCode.BadRequest);
                await badRequest.WriteStringAsync(
                    "Invalid request. Category, SKU and Name are required and Price must be >= 0.");
                return badRequest;
            }

            var menuItem = await _tableStorageService.CreateMenuItemAsync(request);
            var response = req.CreateResponse(HttpStatusCode.Created);
            await response.WriteAsJsonAsync(menuItem);
            return response;
        }
        catch (Azure.RequestFailedException ex) when (ex.Status == 409)
        {
            var conflict = req.CreateResponse(HttpStatusCode.Conflict);
            await conflict.WriteStringAsync("A menu item with this category and SKU already exists.");
            return conflict;
        }
        catch (JsonException)
        {
            var badRequest = req.CreateResponse(HttpStatusCode.BadRequest);
            await badRequest.WriteStringAsync("Request body must contain valid JSON.");
            return badRequest;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating menu item.");
            var response = req.CreateResponse(HttpStatusCode.InternalServerError);
            await response.WriteStringAsync("An error occurred while creating the menu item.");
            return response;
        }
    }
}
