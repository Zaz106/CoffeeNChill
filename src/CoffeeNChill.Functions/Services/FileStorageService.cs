using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using CoffeeNChill.Functions.Interfaces;
using CoffeeNChill.Functions.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace CoffeeNChill.Functions.Services;

// Staff documents are stored in the "staff-docs" Blob container rather than an
// Azure File Share, because Azurite does not emulate the Azure Files service.
public class FileStorageService : IFileStorageService
{
    private const string ContainerName = "staff-docs";

    private readonly BlobContainerClient _containerClient;

    public FileStorageService(IConfiguration configuration)
    {
        string connectionString =
            configuration["AzureWebJobsStorage"]
            ?? throw new InvalidOperationException(
                "AzureWebJobsStorage connection string is missing.");

        _containerClient = new BlobContainerClient(connectionString, ContainerName);
        _containerClient.CreateIfNotExists();
    }

    public async Task<StaffDocument> UploadDocumentAsync(IFormFile file)
    {
        BlobClient blobClient = _containerClient.GetBlobClient(file.FileName);

        var blobHttpHeaders = new BlobHttpHeaders
        {
            ContentType = file.ContentType
        };

        await using (Stream stream = file.OpenReadStream())
        {
            await blobClient.UploadAsync(
                stream,
                new BlobUploadOptions { HttpHeaders = blobHttpHeaders },
                CancellationToken.None);
        }

        return new StaffDocument
        {
            FileName = file.FileName,
            FileExtension = Path.GetExtension(file.FileName).ToLowerInvariant(),
            ContentType = file.ContentType,
            FileSize = file.Length,
            UploadedOn = DateTimeOffset.UtcNow,
            ContainerName = ContainerName
        };
    }

    public async Task<List<StaffDocument>> GetAllDocumentsAsync()
    {
        var documents = new List<StaffDocument>();

        await foreach (BlobItem blobItem in _containerClient.GetBlobsAsync())
        {
            documents.Add(new StaffDocument
            {
                FileName = blobItem.Name,
                FileExtension = Path.GetExtension(blobItem.Name).ToLowerInvariant(),
                ContentType = blobItem.Properties.ContentType ?? "application/octet-stream",
                FileSize = blobItem.Properties.ContentLength ?? 0,
                UploadedOn = blobItem.Properties.LastModified ?? DateTimeOffset.MinValue,
                ContainerName = ContainerName
            });
        }

        return documents;
    }

    public async Task<Stream?> DownloadDocumentAsync(string fileName)
    {
        BlobClient blobClient = _containerClient.GetBlobClient(fileName);

        if (!await blobClient.ExistsAsync())
        {
            return null;
        }

        var memoryStream = new MemoryStream();
        await blobClient.DownloadToAsync(memoryStream);
        memoryStream.Position = 0;
        return memoryStream;
    }

    public async Task<bool> DeleteDocumentAsync(string fileName)
    {
        BlobClient blobClient = _containerClient.GetBlobClient(fileName);
        return await blobClient.DeleteIfExistsAsync();
    }
}
