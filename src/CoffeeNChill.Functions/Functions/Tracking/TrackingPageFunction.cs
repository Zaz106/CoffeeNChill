using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;

namespace CoffeeNChill.Functions.Functions.Tracking;

public class TrackingPageFunction
{
    [Function("TrackingPage")]
    public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "tracking")] HttpRequest request)
    {
        var html = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "wwwroot", "tracking.html"), request.HttpContext.RequestAborted);
        return new ContentResult { Content = html, ContentType = "text/html; charset=utf-8", StatusCode = 200 };
    }
}
