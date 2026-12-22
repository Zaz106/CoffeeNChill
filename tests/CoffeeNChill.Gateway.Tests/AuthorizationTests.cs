using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace CoffeeNChill.Gateway.Tests;

/// <summary>End-to-end access rules: public routes, 401 (no/bad token) and 403 (wrong role).</summary>
public class AuthorizationTests(GatewayFactory factory) : IClassFixture<GatewayFactory>
{
    private static readonly object NewItem = new { category = "Hot Drinks", sku = "COF-100", name = "Latte", description = "Milky", price = 35, isAvailable = true };
    private static readonly object NewOrder = new { customerName = "Jane Smith", selectedItemSKUs = new[] { "COF-001" }, totalPrice = 28.5 };

    [Fact]
    public async Task Anonymous_CanReadMenu()
    {
        var response = await factory.ClientFor(null).GetAsync("/api/menu");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var items = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("COF-001", items[0].GetProperty("sku").GetString());
        Assert.Equal("Hot Drinks", items[0].GetProperty("category").GetString());
    }

    [Fact]
    public async Task Anonymous_CanPlaceOrder_AndGetsAccepted()
    {
        var response = await factory.ClientFor(null).PostAsJsonAsync("/api/orders/queue", NewOrder);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
    }

    [Fact]
    public async Task Anonymous_CanTrackOrder()
    {
        var response = await factory.ClientFor(null).GetAsync("/api/orders/status/ORD-TEST-1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Anonymous_CreateMenuItem_Is401WithProblemBody()
    {
        var response = await factory.ClientFor(null).PostAsJsonAsync("/api/menu", NewItem);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Customer_CreateMenuItem_Is403()
    {
        var response = await factory.ClientFor("Customer").PostAsJsonAsync("/api/menu", NewItem);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Staff_CreateMenuItem_Is201WithLocation()
    {
        var response = await factory.ClientFor("Staff").PostAsJsonAsync("/api/menu", NewItem);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
    }

    [Fact]
    public async Task Admin_DeleteMenuItem_Is204()
    {
        var response = await factory.ClientFor("Admin").DeleteAsync("/api/menu/Hot%20Drinks/COF-100");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Staff_CreateMenuItemWithNegativePrice_Is400()
    {
        var response = await factory.ClientFor("Staff").PostAsJsonAsync("/api/menu",
            new { category = "Hot Drinks", sku = "COF-101", name = "Bad", price = -5 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Anonymous_ListDocuments_Is401()
    {
        var response = await factory.ClientFor(null).GetAsync("/api/documents");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Customer_ListDocuments_Is403()
    {
        var response = await factory.ClientFor("Customer").GetAsync("/api/documents");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Staff_ListDocuments_Is200()
    {
        var response = await factory.ClientFor("Staff").GetAsync("/api/documents");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Staff_DownloadDocument_StreamsFile()
    {
        var response = await factory.ClientFor("Staff").GetAsync("/api/documents/download/sample-recipe.pdf");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("%PDF", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Staff_UploadDisallowedFileType_Is400()
    {
        using var form = new MultipartFormDataContent
        {
            { new ByteArrayContent("hello"u8.ToArray()) { Headers = { ContentType = new MediaTypeHeaderValue("text/plain") } }, "file", "notes.txt" }
        };

        var response = await factory.ClientFor("Staff").PostAsync("/api/documents/upload", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Staff_UploadPdf_Is201()
    {
        using var form = new MultipartFormDataContent
        {
            { new ByteArrayContent("%PDF-1.4"u8.ToArray()) { Headers = { ContentType = new MediaTypeHeaderValue("application/pdf") } }, "file", "recipe.pdf" }
        };

        var response = await factory.ClientFor("Staff").PostAsync("/api/documents/upload", form);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Anonymous_UpdateOrderStatus_Is401()
    {
        var response = await factory.ClientFor(null).PutAsJsonAsync("/api/orders/status/ORD-TEST-1", new { status = "Preparing" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Staff_UpdateOrderStatus_Is200()
    {
        var response = await factory.ClientFor("Staff").PutAsJsonAsync("/api/orders/status/ORD-TEST-1", new { status = "Preparing" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Staff_UpdateOrderStatusWithInvalidValue_Is400()
    {
        var response = await factory.ClientFor("Staff").PutAsJsonAsync("/api/orders/status/ORD-TEST-1", new { status = "Teleported" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task TamperedToken_Is401()
    {
        var token = factory.TokenFor("Admin");
        var tampered = token[..^3] + (token[^3] == 'A' ? 'B' : 'A') + token[^2..];
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tampered);

        var response = await client.PostAsJsonAsync("/api/menu", NewItem);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Downstream404_IsPassedThroughAsProblemDetails()
    {
        var response = await factory.ClientFor(null).GetAsync("/api/menu/Hot%20Drinks/MISSING");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(404, problem.GetProperty("status").GetInt32());
        Assert.True(problem.TryGetProperty("traceId", out _));
    }

    [Fact]
    public async Task Downstream500_BecomesBadGateway_WithoutLeakingDetails()
    {
        var response = await factory.ClientFor(null).GetAsync("/api/menu/Hot%20Drinks/BROKEN");

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.DoesNotContain("boom", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task UnreachableFunctions_Is503()
    {
        var response = await factory.ClientFor(null).GetAsync("/api/menu/Hot%20Drinks/OFFLINE");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task Health_IsPublic_AndReportsDependencies()
    {
        var response = await factory.ClientFor(null).GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Healthy", body.GetProperty("status").GetString());
        Assert.Equal(2, body.GetProperty("checks").GetArrayLength());
    }

    [Fact]
    public async Task Register_Login_Me_FullFlow()
    {
        var client = factory.ClientFor(null);
        var email = $"flow-{Guid.NewGuid():N}@campus.ac.za";

        var register = await client.PostAsJsonAsync("/api/auth/register",
            new { email, password = "Password1", fullName = "Flow Student" });
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        Assert.DoesNotContain("passwordHash", await register.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);

        var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "Password1" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString();

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var me = await client.GetFromJsonAsync<JsonElement>("/api/auth/me");
        Assert.Equal("Customer", me.GetProperty("role").GetString());
        Assert.Equal(email, me.GetProperty("email").GetString());

        // A customer token must not unlock staff routes.
        var forbidden = await client.PostAsJsonAsync("/api/menu", NewItem);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
    }

    [Fact]
    public async Task Register_StaffAnonymously_Is403_ButAdminCanCreateStaff()
    {
        var email = $"staff-{Guid.NewGuid():N}@campus.ac.za";
        var body = new { email, password = "Password1", fullName = "New Barista", role = "Staff" };

        var anonymous = await factory.ClientFor(null).PostAsJsonAsync("/api/auth/register", body);
        Assert.Equal(HttpStatusCode.Forbidden, anonymous.StatusCode);

        var byAdmin = await factory.ClientFor("Admin").PostAsJsonAsync("/api/auth/register", body);
        Assert.Equal(HttpStatusCode.Created, byAdmin.StatusCode);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Is401()
    {
        var response = await factory.ClientFor(null).PostAsJsonAsync("/api/auth/login",
            new { email = "nobody@campus.ac.za", password = "WrongPass1" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Swagger_DocumentIsPublished_WithBearerScheme()
    {
        var response = await factory.ClientFor(null).GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"bearer\"", json);
        Assert.Contains("/api/auth/login", json);
    }
}
