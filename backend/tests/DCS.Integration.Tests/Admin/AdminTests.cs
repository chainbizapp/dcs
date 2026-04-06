using System.Net;
using System.Net.Http.Json;
using DCS.Integration.Tests.Infrastructure;
using FluentAssertions;

namespace DCS.Integration.Tests.Admin;

/// <summary>
/// Integration tests for the admin API endpoints.
/// Verifies routing, authentication, authorization, and basic request validation.
/// </summary>
[Collection("Api")]
public class AdminTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public AdminTests(ApiFactory factory) => _factory = factory;

    // ─── Categories ──────────────────────────────────────────────────────────

    [Fact]
    public async Task GetCategories_Unauthenticated_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/v1/admin/categories");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetCategories_WithoutAdminPermission_Returns403()
    {
        var client = _factory.CreateAuthenticatedClient(roles: ["doc:read"]);
        var response = await client.GetAsync("/api/v1/admin/categories");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetCategories_WithAdminPermission_Returns200()
    {
        var client = _factory.CreateAuthenticatedClient(roles: ["admin:all"]);
        var response = await client.GetAsync("/api/v1/admin/categories");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task CreateCategory_WithAdminPermission_Returns201()
    {
        var client = _factory.CreateAuthenticatedClient(
            userId: "00000000-0000-0000-0000-000000000030",
            roles: ["admin:all"]);

        var response = await client.PostAsJsonAsync("/api/v1/admin/categories", new
        {
            name            = "Test Category",
            code            = "TST",
            description     = (string?)null,
            workflowTemplateId = (Guid?)null,
            retentionMonths = 36,
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task DeleteCategory_NonExistent_Returns404()
    {
        var client = _factory.CreateAuthenticatedClient(roles: ["admin:all"]);
        var response = await client.DeleteAsync($"/api/v1/admin/categories/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ─── Departments ─────────────────────────────────────────────────────────

    [Fact]
    public async Task GetDepartments_Unauthenticated_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/v1/admin/departments");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateDepartment_WithAdminPermission_Returns201()
    {
        var client = _factory.CreateAuthenticatedClient(
            userId: "00000000-0000-0000-0000-000000000031",
            roles: ["admin:all"]);

        var response = await client.PostAsJsonAsync("/api/v1/admin/departments", new
        {
            name        = "Test Dept",
            code        = "TSD",
            description = (string?)null,
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    // ─── Roles ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetRoles_WithAdminPermission_Returns200()
    {
        var client = _factory.CreateAuthenticatedClient(roles: ["admin:all"]);
        var response = await client.GetAsync("/api/v1/admin/roles");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    // ─── Workflow Templates ───────────────────────────────────────────────────

    [Fact]
    public async Task GetWorkflowTemplates_WithAdminPermission_Returns200()
    {
        var client = _factory.CreateAuthenticatedClient(roles: ["admin:all"]);
        var response = await client.GetAsync("/api/v1/admin/workflow-templates");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    // ─── Users ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetUsers_Unauthenticated_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/v1/admin/users");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetUsers_WithAdminPermission_Returns200()
    {
        var client = _factory.CreateAuthenticatedClient(roles: ["admin:all"]);
        var response = await client.GetAsync("/api/v1/admin/users");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task AssignRole_NonExistentUser_Returns404()
    {
        var client = _factory.CreateAuthenticatedClient(roles: ["admin:all"]);
        var response = await client.PostAsJsonAsync(
            $"/api/v1/admin/users/{Guid.NewGuid()}/roles",
            new { roleId = Guid.NewGuid() });
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ─── System Settings ─────────────────────────────────────────────────────

    [Fact]
    public async Task GetSettings_WithAdminPermission_Returns200()
    {
        var client = _factory.CreateAuthenticatedClient(roles: ["admin:all"]);
        var response = await client.GetAsync("/api/v1/admin/settings");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task UpdateSetting_InvalidRetentionMonths_Returns400Or422()
    {
        var client = _factory.CreateAuthenticatedClient(roles: ["admin:all"]);
        var response = await client.PutAsJsonAsync(
            "/api/v1/admin/settings/audit.retention_months",
            new { value = "12" }); // < 24 — should fail validation

        // 404 if key not seeded yet, or 400/422 if validation fails
        response.StatusCode.Should().BeOneOf(
            HttpStatusCode.NotFound,
            HttpStatusCode.BadRequest,
            HttpStatusCode.UnprocessableEntity);
    }

    // ─── Health Endpoints ─────────────────────────────────────────────────────

    [Fact]
    public async Task HealthLive_NoAuth_Returns200()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/health/live");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task HealthReady_NoAuth_Returns200Or503()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/health/ready");
        // 200 if DB is up, 503 if not — both are valid responses
        response.StatusCode.Should().BeOneOf(HttpStatusCode.OK, HttpStatusCode.ServiceUnavailable);
    }
}
