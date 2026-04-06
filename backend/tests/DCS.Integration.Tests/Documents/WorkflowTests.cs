using System.Net;
using System.Net.Http.Json;
using DCS.Integration.Tests.Infrastructure;
using FluentAssertions;

namespace DCS.Integration.Tests.Documents;

/// <summary>
/// Contract-level integration tests for the workflow endpoints.
/// These tests verify routing, authentication, and basic request validation
/// without asserting full business logic (which requires seeded workflow templates + DB data).
/// </summary>
[Collection("Api")]
public class WorkflowTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public WorkflowTests(ApiFactory factory) => _factory = factory;

    // ─── POST .../versions/{id}/submit ───────────────────────────────────────

    [Fact]
    public async Task Submit_Unauthenticated_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync(
            $"/api/v1/documents/{Guid.NewGuid()}/versions/{Guid.NewGuid()}/submit",
            new { submissionNote = "test" });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Submit_NonExistentDocument_Returns404Or400()
    {
        var client = _factory.CreateAuthenticatedClient(roles: ["doc:submit"]);
        var response = await client.PostAsJsonAsync(
            $"/api/v1/documents/{Guid.NewGuid()}/versions/{Guid.NewGuid()}/submit",
            new { submissionNote = (string?)null });

        // 404 (doc not found) or 400 (domain rule) — both acceptable without seeded data
        response.StatusCode.Should().BeOneOf(HttpStatusCode.NotFound, HttpStatusCode.BadRequest);
    }

    // ─── POST .../versions/{id}/approve ──────────────────────────────────────

    [Fact]
    public async Task Approve_Unauthenticated_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync(
            $"/api/v1/documents/{Guid.NewGuid()}/versions/{Guid.NewGuid()}/approve",
            new { comment = (string?)null });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Approve_NonExistentDocument_Returns404Or400()
    {
        var client = _factory.CreateAuthenticatedClient(roles: ["doc:approve"]);
        var response = await client.PostAsJsonAsync(
            $"/api/v1/documents/{Guid.NewGuid()}/versions/{Guid.NewGuid()}/approve",
            new { comment = (string?)null });

        response.StatusCode.Should().BeOneOf(HttpStatusCode.NotFound, HttpStatusCode.BadRequest);
    }

    // ─── POST .../versions/{id}/reject ───────────────────────────────────────

    [Fact]
    public async Task Reject_Unauthenticated_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync(
            $"/api/v1/documents/{Guid.NewGuid()}/versions/{Guid.NewGuid()}/reject",
            new { reason = "security concern" });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Reject_EmptyReason_Returns422()
    {
        var client = _factory.CreateAuthenticatedClient(roles: ["doc:approve"]);
        var response = await client.PostAsJsonAsync(
            $"/api/v1/documents/{Guid.NewGuid()}/versions/{Guid.NewGuid()}/reject",
            new { reason = "" });

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    // ─── POST .../mark-obsolete ───────────────────────────────────────────────

    [Fact]
    public async Task MarkObsolete_Unauthenticated_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync(
            $"/api/v1/documents/{Guid.NewGuid()}/mark-obsolete",
            new { reason = "superseded" });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task MarkObsolete_EmptyReason_Returns422()
    {
        var client = _factory.CreateAuthenticatedClient(roles: ["doc:obsolete"]);
        var response = await client.PostAsJsonAsync(
            $"/api/v1/documents/{Guid.NewGuid()}/mark-obsolete",
            new { reason = "" });

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    // ─── GET .../versions/{id}/workflow ──────────────────────────────────────

    [Fact]
    public async Task GetWorkflow_Unauthenticated_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync(
            $"/api/v1/documents/{Guid.NewGuid()}/versions/{Guid.NewGuid()}/workflow");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetWorkflow_NonExistentVersion_Returns404()
    {
        var client = _factory.CreateAuthenticatedClient();
        var response = await client.GetAsync(
            $"/api/v1/documents/{Guid.NewGuid()}/versions/{Guid.NewGuid()}/workflow");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ─── POST .../mark-effective ─────────────────────────────────────────────

    [Fact]
    public async Task MarkEffective_Unauthenticated_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync(
            $"/api/v1/documents/{Guid.NewGuid()}/mark-effective",
            new { versionId = Guid.NewGuid() });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
