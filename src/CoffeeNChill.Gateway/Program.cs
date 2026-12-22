using CoffeeNChill.Gateway.Extensions;
using CoffeeNChill.Gateway.HealthChecks;
using CoffeeNChill.Gateway.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddCoffeeNChillAuth(builder.Configuration);
builder.Services.AddFunctionsGateway(builder.Configuration);
builder.Services.AddCoffeeNChillSwagger();
builder.Services.AddCoffeeNChillHealthChecks();
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseCoffeeNChillSwagger();
app.UseStaticFiles();
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapCoffeeNChillHealthChecks();

app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
app.MapGet("/tracking", (IWebHostEnvironment env) =>
{
    var file = env.WebRootFileProvider.GetFileInfo("tracking.html");
    return file.Exists
        ? Results.File(file.CreateReadStream(), "text/html; charset=utf-8")
        : Results.NotFound();
}).ExcludeFromDescription();

app.Run();

public partial class Program;
