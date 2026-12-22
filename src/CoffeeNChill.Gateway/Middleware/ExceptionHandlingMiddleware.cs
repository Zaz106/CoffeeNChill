using System.Diagnostics;
using System.Text.Json;
using Azure;
using CoffeeNChill.Gateway.Services.Downstream;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeNChill.Gateway.Middleware;

/// <summary>
/// Global error handler. Converts every unhandled failure into an RFC 7807
/// <see cref="ProblemDetails"/> response carrying a trace id, and logs it.
/// </summary>
public sealed class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger,
    IHostEnvironment environment)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // Client disconnected: nothing to send back.
            context.Response.StatusCode = 499;
        }
        catch (Exception ex)
        {
            if (context.Response.HasStarted)
            {
                logger.LogError(ex, "Unhandled error after the response had started.");
                throw;
            }

            var (status, title, detail) = Map(ex);
            var traceId = Activity.Current?.Id ?? context.TraceIdentifier;

            if (status >= 500) logger.LogError(ex, "{Title} (HTTP {Status}) trace {TraceId}", title, status, traceId);
            else logger.LogWarning("{Title} (HTTP {Status}): {Detail} trace {TraceId}", title, status, detail, traceId);

            var problem = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = detail,
                Instance = context.Request.Path
            };
            problem.Extensions["traceId"] = traceId;

            context.Response.Clear();
            context.Response.StatusCode = status;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(problem, JsonOptions));
        }
    }

    private (int Status, string Title, string Detail) Map(Exception ex) => ex switch
    {
        DownstreamException { StatusCode: >= 400 and < 500 } d =>
            (d.StatusCode, ReasonFor(d.StatusCode), d.Detail),
        DownstreamException d =>
            (StatusCodes.Status502BadGateway, "Bad gateway",
                "The Functions service failed to process the request."
                + (environment.IsDevelopment() ? $" ({d.Detail})" : string.Empty)),
        HttpRequestException or TaskCanceledException =>
            (StatusCodes.Status503ServiceUnavailable, "Service unavailable",
                "The Functions service is unavailable. Please try again shortly."),
        RequestFailedException =>
            (StatusCodes.Status503ServiceUnavailable, "Service unavailable",
                "Table storage is unavailable. Please try again shortly."),
        BadHttpRequestException b =>
            (b.StatusCode, ReasonFor(b.StatusCode), "The request could not be read."),
        _ =>
            (StatusCodes.Status500InternalServerError, "Internal server error",
                environment.IsDevelopment() ? ex.Message : "An unexpected error occurred.")
    };

    private static string ReasonFor(int status) => status switch
    {
        400 => "Bad request",
        401 => "Unauthorized",
        403 => "Forbidden",
        404 => "Not found",
        409 => "Conflict",
        413 => "Payload too large",
        415 => "Unsupported media type",
        _ => "Request failed"
    };
}
