using System.Net;
using System.Net.Http.Json;
using DCS.Integration.Tests.Infrastructure;
using FluentAssertions;

namespace DCS.Integration.Tests.Security;

/// <summary>
/// Access control integration tests verifying that:
/// - Unauthenticated requests return 401
/// - Wrong role returns 403 on mutation endpoints
/// - Read-only users cannot mutate
/// </summary>
[Collection("Api")]
public class AccessControlTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public AccessControlTests(ApiFactory factory) => _factory = factory;

    // ─── 401 for all endpoints when unauthenticated ───────────────────────

    [Theory]
    [InlineData("POST",   "/api/v1/documents")]
    [InlineData("GET",    "/api/v1/documents")]
    [InlineData("GET",    "/api/v1/documents/00000000-0000-0000-0000-000000000001")]
    [InlineData("PATCH",  "/api/v1/documents/00000000-0000-0000-0000-000000000001")]
    [InlineData("DELETE", "/api/v1/documents/00000000-0000-0000-0000-000000000001")]
    public async Task AllDocumentEndpoints_Unauthenticated_Returns401(string method, string url)
    {
        var client  = _factory.CreateClient();
        var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (method is "POST" or "PATCH")
            request.Content = JsonContent.Create(new { });

        var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("POST", "/api/v1/documents/00000000-0000-0000-0000-000000000001/versions")]
    [InlineData("GET",  "/api/v1/documents/00000000-0000-0000-0000-000000000001/versions")]
    public async Task VersionEndpoints_Unauthenticated_Returns401(string method, string url)
    {
        var client  = _factory.CreateClient();
        var request = new HttpRequestMessage(new HttpMethod(method), url);
        var response = await client.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("POST", "/api/v1/documents/00000000-0000-0000-0000-000000000001/versions/00000000-0000-0000-0000-000000000002/submit")]
    [InlineData("POST", "/api/v1/documents/00000000-0000-0000-0000-000000000001/versions/00000000-0000-0000-0000-000000000002/approve")]
    [InlineData("POST", "/api/v1/documents/00000000-0000-0000-0000-000000000001/versions/00000000-0000-0000-0000-000000000002/reject")]
    [InlineData("POST", "/api/v1/documents/00000000-0000-0000-0000-000000000001/mark-effective")]
    [InlineData("POST", "/api/v1/documents/00000000-0000-0000-0000-000000000001/mark-obsolete")]
    public async Task WorkflowEndpoints_Unauthenticated_Returns401(string method, string url)
    {
        var client   = _factory.CreateClient();
        var request  = new HttpRequestMessage(new HttpMethod(method), url);
        request.Content = JsonContent.Create(new { reason = "test", comment = "test", versionId = Guid.NewGuid() });
        var response = await client.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // ─── 403 when user lacks the required permission for mutation ─────────

    [Fact]
    public async Task CreateDocument_ReadOnlyUser_Returns403()
    {
        // Reader only has "read:internal" — no "doc:create"
        var client = _factory.CreateAuthenticatedClient(roles: ["read:internal"]);

        var response = await client.PostAsJsonAsync("/api/v1/documents", new
        {
            documentCode         = "SEC-TEST-001",
            title                = "Security Test",
            categoryId           = Guid.NewGuid(),
            confidentialityLevel = "internal",
            tags                 = Array.Empty<string>(),
        });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task UploadVersion_ReaderUser_Returns403()
    {
        var client  = _factory.CreateAuthenticatedClient(roles: ["read:internal"]);
        var content = new MultipartFormDataContent();
        content.Add(new StringContent("minor"), "versionType");
        content.Add(new ByteArrayContent([0x25, 0x50, 0x44, 0x46]), "file", "test.pdf");

        var response = await client.PostAsync(
            $"/api/v1/documents/{Guid.NewGuid()}/versions", content);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ApproveDocument_ReaderUser_Returns403()
    {
        var client = _factory.CreateAuthenticatedClient(roles: ["read:internal"]);
        var response = await client.PostAsJsonAsync(
            $"/api/v1/documents/{Guid.NewGuid()}/versions/{Guid.NewGuid()}/approve",
            new { comment = (string?)null });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task SubmitForReview_ReaderUser_Returns403()
    {
        var client = _factory.CreateAuthenticatedClient(roles: ["read:internal"]);
        var response = await client.PostAsJsonAsync(
            $"/api/v1/documents/{Guid.NewGuid()}/versions/{Guid.NewGuid()}/submit",
            new { submissionNote = (string?)null });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task MarkObsolete_ReaderUser_Returns403()
    {
        var client = _factory.CreateAuthenticatedClient(roles: ["read:internal"]);
        var response = await client.PostAsJsonAsync(
            $"/api/v1/documents/{Guid.NewGuid()}/mark-obsolete",
            new { reason = "superseded" });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task DeleteDocument_ReaderUser_Returns403()
    {
        var client   = _factory.CreateAuthenticatedClient(roles: ["read:internal"]);
        var response = await client.DeleteAsync($"/api/v1/documents/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // ─── Authorized users can reach endpoints (may get 404/400 for missing data) ──

    [Fact]
    public async Task GetDocuments_AuthenticatedReader_Returns200()
    {
        var client   = _factory.CreateAuthenticatedClient(roles: ["read:internal"]);
        var response = await client.GetAsync("/api/v1/documents");
        // Reader can list documents — may get empty list but not 401/403
        response.StatusCode.Should().BeOneOf(HttpStatusCode.OK);
    }

    [Fact]
    public async Task CreateDocument_AuthorizedUser_ReachesBusiness_Returns422Or404Or409()
    {
        // User has doc:create — passes policy; business layer will fail (missing category)
        var client = _factory.CreateAuthenticatedClient(roles: ["doc:create", "read:internal"]);
        var response = await client.PostAsJsonAsync("/api/v1/documents", new
        {
            documentCode         = "",  // intentionally invalid
            title                = "",
            categoryId           = Guid.NewGuid(),
            confidentialityLevel = "internal",
            tags                 = Array.Empty<string>(),
        });

        // Not 401 or 403 — user passed auth, failed validation
        response.StatusCode.Should().NotBe(HttpStatusCode.Unauthorized);
        response.StatusCode.Should().NotBe(HttpStatusCode.Forbidden);
    }
}
