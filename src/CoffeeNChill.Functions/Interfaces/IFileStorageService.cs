using CoffeeNChill.Functions.Models;
using Microsoft.AspNetCore.Http;

namespace CoffeeNChill.Functions.Interfaces;

public interface IFileStorageService
{
    Task<StaffDocument> UploadDocumentAsync(IFormFile file);
    Task<List<StaffDocument>> GetAllDocumentsAsync();
    Task<Stream?> DownloadDocumentAsync(string fileName);
    Task<bool> DeleteDocumentAsync(string fileName);
}
