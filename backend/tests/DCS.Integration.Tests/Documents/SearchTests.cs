using System.Net;
using System.Net.Http.Json;
using DCS.Integration.Tests.Infrastructure;
using FluentAssertions;

namespace DCS.Integration.Tests.Documents;

/// <summary>
/// Integration tests for GET /api/v1/documents search and pagination.
/// These tests exercise the endpoint contract. Full search-result tests
/// require seeded documents and are marked with [Trait("Category", "DataDriven")].
/// </summary>
[Collection("Api")]
public class SearchTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public SearchTests(ApiFactory factory) => _factory = factory;

    // ─── Basic access ─────────────────────────────────────────────────────────

    [Fact]
    public async Task GetDocuments_Unauthenticated_Returns401()
    {
        var client   = _factory.CreateClient();
        var response = await client.GetAsync("/api/v1/documents");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetDocuments_Authenticated_Returns200WithPaginatedShape()
    {
        var client   = _factory.CreateAuthenticatedClient();
        var response = await client.GetAsync("/api/v1/documents");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<PaginatedResponse>();
        body.Should().NotBeNull();
        body!.Items.Should().NotBeNull();
        body.Page.Should().Be(1);
        body.PageSize.Should().Be(25); // default
    }

    // ─── Pagination defaults & bounds ────────────────────────────────────────

    [Fact]
    public async Task GetDocuments_DefaultPagination_PageIs1AndSizeIs25()
    {
        var client   = _factory.CreateAuthenticatedClient();
        var response = await client.GetAsync("/api/v1/documents");
        var body     = await response.Content.ReadFromJsonAsync<PaginatedResponse>();

        body!.Page.Should().Be(1);
        body.PageSize.Should().Be(25);
    }

    [Fact]
    public async Task GetDocuments_PageSizeExceeds100_ClampsTo100()
    {
        var client   = _factory.CreateAuthenticatedClient();
        var response = await client.GetAsync("/api/v1/documents?pageSize=500");
        var body     = await response.Content.ReadFromJsonAsync<PaginatedResponse>();

        body!.PageSize.Should().Be(100);
    }

    [Fact]
    public async Task GetDocuments_PageSizeZero_ClampsToMinimum()
    {
        var client   = _factory.CreateAuthenticatedClient();
        // pageSize=0 should clamp to 1
        var response = await client.GetAsync("/api/v1/documents?pageSize=0");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<PaginatedResponse>();
        body!.PageSize.Should().BeGreaterThanOrEqualTo(1);
    }

    // ─── Empty results are OK ─────────────────────────────────────────────────

    [Fact]
    public async Task GetDocuments_EmptyResultSet_Returns200WithEmptyItems()
    {
        var client   = _factory.CreateAuthenticatedClient();
        // Very specific search that shouldn't match anything
        var response = await client.GetAsync(
            "/api/v1/documents?q=ZZZNOMATCH9999&state=archived");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<PaginatedResponse>();
        body!.Items.Should().BeEmpty();
        body.TotalCount.Should().Be(0);
    }

    // ─── All query parameters are accepted ───────────────────────────────────

    [Fact]
    public async Task GetDocuments_AllFilters_DoesNotReturn400Or500()
    {
        var client = _factory.CreateAuthenticatedClient(roles: ["read:restricted", "admin:all"]);
        var url    = "/api/v1/documents?" + string.Join("&", new[]
        {
            "q=policy",
            "state=draft",
            $"categoryId={Guid.NewGuid()}",
            $"departmentId={Guid.NewGuid()}",
            $"ownerId={Guid.NewGuid()}",
            "confidentialityLevel=internal",
            "effectiveDateFrom=2025-01-01",
            "effectiveDateTo=2027-01-01",
            "reviewDueDateFrom=2025-01-01",
            "reviewDueDateTo=2027-12-31",
            "sortBy=title",
            "sortDir=asc",
            "page=1",
            "pageSize=10",
        });

        var response = await client.GetAsync(url);

        response.StatusCode.Should().BeOneOf(
            HttpStatusCode.OK,            // success, no matches
            HttpStatusCode.NoContent);    // some impls return 204; both valid
        // Must NOT be 400 or 500
        ((int)response.StatusCode).Should().BeLessThan(400);
    }

    [Theory]
    [InlineData("sortBy=createdAt&sortDir=asc")]
    [InlineData("sortBy=updatedAt&sortDir=desc")]
    [InlineData("sortBy=title&sortDir=asc")]
    [InlineData("sortBy=documentCode&sortDir=asc")]
    [InlineData("sortBy=reviewDueDate&sortDir=desc")]
    public async Task GetDocuments_ValidSortOptions_Returns200(string sortQuery)
    {
        var client   = _factory.CreateAuthenticatedClient();
        var response = await client.GetAsync($"/api/v1/documents?{sortQuery}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    // ─── Access filtering: reader sees only accessible documents ─────────────

    [Fact]
    public async Task GetDocuments_ReaderWithInternalAccess_Receives200()
    {
        // Reader (read:internal) can call list — sees no confidential/restricted docs
        var client   = _factory.CreateAuthenticatedClient(roles: ["read:internal"]);
        var response = await client.GetAsync("/api/v1/documents");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    // ─── Helper types ─────────────────────────────────────────────────────────

    private record PaginatedResponse(
        List<object> Items,
        int TotalCount,
        int Page,
        int PageSize,
        int TotalPages,
        bool HasNextPage,
        bool HasPreviousPage);
}
