using CoffeeNChill.Gateway.DTOs.Documents;
using CoffeeNChill.Gateway.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeNChill.Gateway.Controllers;

/// <summary>Operational staff documents (recipes, manuals, policies). Admin and Staff only.</summary>
[ApiController]
[Route("api/documents")]
[Authorize(Roles = "Admin,Staff")]
public class DocumentsController(IFunctionsClient functions) : ControllerBase
{
    private const long MaxFileBytes = 10 * 1024 * 1024;
    private const int MaxFileNameLength = 150;
    private static readonly string[] AllowedExtensions = [".pdf", ".doc", ".docx"];

    /// <summary>
    /// Document names are used as storage keys and as URL segments, so they must be a plain file name:
    /// no folder separators (which would create files that cannot be downloaded or deleted),
    /// no control characters and no leading dot.
    /// </summary>
    /// <returns>An error message, or <c>null</c> when the name is acceptable.</returns>
    public static string? ValidateFileName(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return "The uploaded file must have a file name.";
        if (fileName.Length > MaxFileNameLength)
            return $"The file name must be {MaxFileNameLength} characters or fewer.";
        if (fileName.Contains('/') || fileName.Contains('\\'))
            return "The file name must not contain / or \\.";
        if (fileName.Any(char.IsControl))
            return "The file name must not contain control characters.";
        if (fileName.StartsWith('.'))
            return "The file name must not start with a dot.";
        return null;
    }

    /// <summary>Uploads a staff document.</summary>
    /// <remarks>Requires the <c>Admin</c> or <c>Staff</c> role. The file is streamed to the staff-docs store.</remarks>
    /// <param name="request">Multipart form with a <c>file</c> field.</param>
    /// <response code="201">Document stored.</response>
    /// <response code="400">Missing, empty, oversized or wrong-type file, or an invalid file name (folder separators, control characters, leading dot).</response>
    /// <response code="401">Missing or invalid token.</response>
    /// <response code="403">The caller's role may not manage documents.</response>
    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(11 * 1024 * 1024)]
    [ProducesResponseType<StaffDocumentResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<StaffDocumentResponse>> Upload([FromForm] UploadDocumentRequest request, CancellationToken ct)
    {
        var file = request.File;
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        var nameError = ValidateFileName(file.FileName);
        if (nameError is not null)
            return Problem(title: "Invalid file", detail: nameError, statusCode: StatusCodes.Status400BadRequest);
        if (file.Length == 0)
            return Problem(title: "Invalid file", detail: "The uploaded file is empty.", statusCode: StatusCodes.Status400BadRequest);
        if (file.Length > MaxFileBytes)
            return Problem(title: "Invalid file", detail: "The file exceeds the 10 MB limit.", statusCode: StatusCodes.Status400BadRequest);
        if (!AllowedExtensions.Contains(extension))
            return Problem(title: "Invalid file", detail: "Only PDF, DOC and DOCX files are allowed.", statusCode: StatusCodes.Status400BadRequest);

        await using var stream = file.OpenReadStream();
        var contentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType;
        var stored = StaffDocumentResponse.From(await functions.UploadDocumentAsync(stream, file.FileName, contentType, ct));
        return CreatedAtAction(nameof(Download), new { fileName = stored.FileName }, stored);
    }

    /// <summary>Lists stored documents with name, size and upload date.</summary>
    /// <remarks>Requires the <c>Admin</c> or <c>Staff</c> role.</remarks>
    /// <response code="200">All stored documents.</response>
    /// <response code="401">Missing or invalid token.</response>
    /// <response code="403">The caller's role may not manage documents.</response>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<StaffDocumentResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<StaffDocumentResponse>>> List(CancellationToken ct) =>
        Ok((await functions.ListDocumentsAsync(ct)).Select(StaffDocumentResponse.From).ToList());

    /// <summary>Downloads a document as a file stream.</summary>
    /// <remarks>Requires the <c>Admin</c> or <c>Staff</c> role.</remarks>
    /// <param name="fileName">Stored file name, e.g. <c>sample-recipe.pdf</c>.</param>
    /// <response code="200">The file content.</response>
    /// <response code="401">Missing or invalid token.</response>
    /// <response code="403">The caller's role may not manage documents.</response>
    /// <response code="404">No document with that name.</response>
    [HttpGet("download/{fileName}")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK, "application/pdf", "application/octet-stream")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Download(string fileName, CancellationToken ct)
    {
        var download = await functions.DownloadDocumentAsync(fileName, ct);
        Response.RegisterForDispose(download);
        return File(download.Content, download.ContentType, download.FileName);
    }

    /// <summary>Deletes a document.</summary>
    /// <remarks>Requires the <c>Admin</c> or <c>Staff</c> role.</remarks>
    /// <param name="fileName">Stored file name.</param>
    /// <response code="204">Document deleted.</response>
    /// <response code="401">Missing or invalid token.</response>
    /// <response code="403">The caller's role may not manage documents.</response>
    /// <response code="404">No document with that name.</response>
    [HttpDelete("{fileName}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(string fileName, CancellationToken ct)
    {
        await functions.DeleteDocumentAsync(fileName, ct);
        return NoContent();
    }
}
