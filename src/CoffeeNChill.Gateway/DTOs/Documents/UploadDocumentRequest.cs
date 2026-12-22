using System.ComponentModel.DataAnnotations;

namespace CoffeeNChill.Gateway.DTOs.Documents;

/// <summary>Multipart form for uploading a staff document.</summary>
public class UploadDocumentRequest
{
    /// <summary>The document: PDF, DOC or DOCX, at most 10 MB.</summary>
    [Required]
    public IFormFile File { get; set; } = default!;
}
