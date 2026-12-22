using Azure;
using Azure.Data.Tables;
using CoffeeNChill.Functions.DTOs;
using CoffeeNChill.Functions.Interfaces;
using CoffeeNChill.Functions.Models;
using Microsoft.Extensions.Configuration;

namespace CoffeeNChill.Functions.Services;

public class TableStorageService : ITableStorageService
{
    private readonly TableClient _tableClient;

    public TableStorageService(IConfiguration configuration)
    {
        string connectionString =
            configuration["AzureWebJobsStorage"]
            ?? throw new InvalidOperationException(
                "AzureWebJobsStorage connection string is missing.");

        _tableClient = new TableClient(connectionString, "MenuItems");
        _tableClient.CreateIfNotExists();
    }

    public async Task<MenuItem> CreateMenuItemAsync(CreateMenuItemRequest request)
    {
        var menuItem = new MenuItem
        {
            PartitionKey = request.Category.Trim(),
            RowKey = request.SKU.Trim(),
            Name = request.Name.Trim(),
            Description = request.Description.Trim(),
            Price = request.Price,
            IsAvailable = request.IsAvailable
        };

        await _tableClient.AddEntityAsync(menuItem);
        return menuItem;
    }

    public async Task<bool> DeleteMenuItemAsync(string category, string sku)
    {
        try
        {
            Response<MenuItem> response =
                await _tableClient.GetEntityAsync<MenuItem>(category, sku);

            await _tableClient.DeleteEntityAsync(
                category,
                sku,
                response.Value.ETag);

            return true;
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return false;
        }
    }

    public async Task<List<MenuItem>> GetAllMenuItemsAsync()
    {
        var menuItems = new List<MenuItem>();

        await foreach (MenuItem item in _tableClient.QueryAsync<MenuItem>())
        {
            menuItems.Add(item);
        }

        return menuItems;
    }

    public async Task<MenuItem?> GetMenuItemAsync(string category, string sku)
    {
        try
        {
            Response<MenuItem> response =
                await _tableClient.GetEntityAsync<MenuItem>(category, sku);

            return response.Value;
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }

    public async Task<List<MenuItem>> GetMenuItemsByCategoryAsync(string category)
    {
        var menuItems = new List<MenuItem>();
        string filter = $"PartitionKey eq '{category.Replace("'", "''")}'";

        await foreach (MenuItem item in _tableClient.QueryAsync<MenuItem>(filter))
        {
            menuItems.Add(item);
        }

        return menuItems;
    }

    public async Task<MenuItem?> UpdateMenuItemAsync(
        string category,
        string sku,
        UpdateMenuItemRequest request)
    {
        try
        {
            Response<MenuItem> response =
                await _tableClient.GetEntityAsync<MenuItem>(category, sku);

            MenuItem menuItem = response.Value;

            menuItem.Name = request.Name.Trim();
            menuItem.Description = request.Description.Trim();
            menuItem.Price = request.Price;
            menuItem.IsAvailable = request.IsAvailable;

            await _tableClient.UpdateEntityAsync(
                menuItem,
                menuItem.ETag,
                TableUpdateMode.Replace);

            return menuItem;
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }
}
