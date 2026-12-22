using CoffeeNChill.Functions.Interfaces;
using CoffeeNChill.Functions.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var host = new HostBuilder()
    .ConfigureFunctionsWebApplication()
    .ConfigureServices(services =>
    {
        services.AddSingleton<ITableStorageService, TableStorageService>();
        services.AddSingleton<IFileStorageService, FileStorageService>();
        services.AddSingleton<IOrderQueueService, OrderQueueService>();
        services.AddSingleton<IOrderStorageService, OrderStorageService>();
        services.AddSingleton<OrderProcessingOptions>();
        services.AddSingleton<OrderProcessor>();
    })
    .Build();

Console.WriteLine("CoffeeNChill order tracker: http://localhost:7071/api/tracking");
host.Run();
