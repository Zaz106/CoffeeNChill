using CoffeeNChill.Gateway.Services.Downstream;

namespace CoffeeNChill.Gateway.DTOs.Documents;

/// <summary>Metadata of a stored staff document.</summary>
public class StaffDocumentResponse
{
    /// <example>barista-recipes.pdf</example>
    public string FileName { get; set; } = string.Empty;

    /// <example>.pdf</example>
    public string FileExtension { get; set; } = string.Empty;

    /// <example>application/pdf</example>
    public string ContentType { get; set; } = string.Empty;

    /// <summary>Size in bytes.</summary>
    /// <example>20480</example>
    public long FileSize { get; set; }

    /// <summary>When the file was uploaded (UTC).</summary>
    public DateTimeOffset UploadedOn { get; set; }

    /// <example>staff-docs</example>
    public string ContainerName { get; set; } = string.Empty;

    public static StaffDocumentResponse From(FunctionsDocument document) => new()
    {
        FileName = document.FileName,
        FileExtension = document.FileExtension,
        ContentType = document.ContentType,
        FileSize = document.FileSize,
        UploadedOn = document.UploadedOn,
        ContainerName = document.ContainerName
    };
}
