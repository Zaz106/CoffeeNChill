using System.Net;
using System.Net.Http.Headers;
using CoffeeNChill.Gateway.Controllers;

namespace CoffeeNChill.Gateway.Tests;

/// <summary>Document names become storage keys and URL segments, so unsafe names are rejected with a 400.</summary>
public class DocumentFileNameTests(GatewayFactory factory) : IClassFixture<GatewayFactory>
{
    [Theory]
    [InlineData("recipe.pdf")]
    [InlineData("my file.pdf")]
    [InlineData("Recipe (v2).docx")]
    [InlineData("résumé.pdf")]
    [InlineData("a#b.pdf")]
    public void ValidateFileName_AcceptsPlainNames(string name) =>
        Assert.Null(DocumentsController.ValidateFileName(name));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("dir/sub.pdf")]
    [InlineData("../../etc/passwd.pdf")]
    [InlineData("..\\win.pdf")]
    [InlineData(".pdf")]
    [InlineData("..pdf")]
    [InlineData("bad\u0000name.pdf")]
    [InlineData("bad\nname.pdf")]
    public void ValidateFileName_RejectsUnsafeNames(string name) =>
        Assert.NotNull(DocumentsController.ValidateFileName(name));

    [Fact]
    public void ValidateFileName_RejectsOverlongNames() =>
        Assert.NotNull(DocumentsController.ValidateFileName(new string('a', 147) + ".pdf"));

    [Theory]
    [InlineData("dir/sub.pdf")]
    [InlineData("../../etc/passwd.pdf")]
    [InlineData("..\\win.pdf")]
    [InlineData(".pdf")]
    public async Task Staff_UploadWithUnsafeFileName_Is400(string fileName)
    {
        var response = await Upload(fileName);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("application/problem+json", response.Content.Headers.ContentType?.ToString());
    }

    [Theory]
    [InlineData("résumé.pdf")]
    [InlineData("my file.pdf")]
    public async Task Staff_UploadWithUnicodeOrSpacedFileName_Is201(string fileName)
    {
        var response = await Upload(fileName);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private async Task<HttpResponseMessage> Upload(string fileName)
    {
        using var form = new MultipartFormDataContent
        {
            { new ByteArrayContent("%PDF-1.4"u8.ToArray()) { Headers = { ContentType = new MediaTypeHeaderValue("application/pdf") } }, "file", fileName }
        };
        return await factory.ClientFor("Staff").PostAsync("/api/documents/upload", form);
    }
}
