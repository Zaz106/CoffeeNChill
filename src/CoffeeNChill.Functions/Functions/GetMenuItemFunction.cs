using CoffeeNChill.Functions.Interfaces;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using System.Net;

namespace CoffeeNChill.Functions.Functions;

public class GetMenuItemFunction
{
    private readonly ITableStorageService _tableStorageService;
    private readonly ILogger<GetMenuItemFunction> _logger;

    public GetMenuItemFunction(
        ITableStorageService tableStorageService,
        ILogger<GetMenuItemFunction> logger)
    {
        _tableStorageService = tableStorageService;
        _logger = logger;
    }

    [Function("GetMenuItem")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "menu/items/{category}/{sku}")]
        HttpRequestData req,
        string category,
        string sku)
    {
        try
        {
            var menuItem = await _tableStorageService.GetMenuItemAsync(category, sku);

            if (menuItem is null)
            {
                var notFound = req.CreateResponse(HttpStatusCode.NotFound);
                await notFound.WriteStringAsync("Menu item not found.");
                return notFound;
            }

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteAsJsonAsync(menuItem);
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving menu item.");
            var response = req.CreateResponse(HttpStatusCode.InternalServerError);
            await response.WriteStringAsync("An error occurred while retrieving the menu item.");
            return response;
        }
    }
}
