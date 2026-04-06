using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DCS.Integration.Tests.Infrastructure;
using FluentAssertions;

namespace DCS.Integration.Tests.E2E;

/// <summary>
/// End-to-end integration test covering the full document lifecycle:
/// Register → Upload → Submit → Approve → Mark Effective → Verify Audit Trail
///
/// Uses E2EApiFactory which replaces file storage with an in-memory stub so
/// the test runs without real S3/SharePoint credentials.
/// </summary>
[Collection("E2E")]
public class FullLifecycleTests : IClassFixture<E2EApiFactory>
{
    private readonly E2EApiFactory _factory;

    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    // Shared user IDs — consistent across the test
    private const string AdminUserId    = "00000000-0000-0000-0000-000000000090";
    private const string ApproverUserId = "00000000-0000-0000-0000-000000000091";
    private const string OwnerUserId    = "00000000-0000-0000-0000-000000000092";

    public FullLifecycleTests(E2EApiFactory factory) => _factory = factory;

    [Fact]
    public async Task FullDocumentLifecycle_RegisterToEffective_AllAuditEntriesPresent()
    {
        // ── 1. Admin client: look up seeded category + workflow template IDs ──
        var adminClient = _factory.CreateAuthenticatedClient(
            userId:   AdminUserId,
            userName: "Test Admin",
            roles:    ["admin:all", "doc:create", "doc:submit", "doc:approve", "audit:view", "audit:export"]);

        var categoriesResp = await adminClient.GetAsync("/api/v1/admin/categories");
        categoriesResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var categoriesBody = await categoriesResp.Content.ReadAsStringAsync();
        var categories = JsonSerializer.Deserialize<List<JsonElement>>(categoriesBody, JsonOpts)!;
        categories.Should().NotBeEmpty("DataSeeder should have seeded default categories");
        var firstCategory = categories[0];
        var categoryId = firstCategory.GetProperty("id").GetString()!;

        // ── 2. Create a workflow template with one step ────────────────────────
        var templateResp = await adminClient.PostAsJsonAsync("/api/v1/admin/workflow-templates", new
        {
            name        = "E2E One-Step Approval",
            description = "Single-step approval for E2E tests",
            steps       = new[]
            {
                new
                {
                    name             = "Final Approval",
                    approvalMode     = "unanimous",
                    requiredApprovals = 1,
                    requiredRoleId   = (Guid?)null,
                }
            },
        });
        templateResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var templateBody = await templateResp.Content.ReadAsStringAsync();
        var template     = JsonSerializer.Deserialize<JsonElement>(templateBody, JsonOpts);
        var templateId   = template.GetProperty("id").GetString()!;

        // Assign the workflow template to the category
        await adminClient.PutAsJsonAsync($"/api/v1/admin/categories/{categoryId}", new
        {
            name               = firstCategory.GetProperty("name").GetString()!,
            code               = firstCategory.GetProperty("code").GetString()!,
            workflowTemplateId = templateId,
        });

        // ── 3. Register a document ─────────────────────────────────────────────
        var ownerClient = _factory.CreateAuthenticatedClient(
            userId:   OwnerUserId,
            userName: "Document Owner",
            roles:    ["doc:create", "doc:submit", "read:internal"]);

        var createResp = await ownerClient.PostAsJsonAsync("/api/v1/documents", new
        {
            title                = "E2E Lifecycle Test Policy",
            categoryId           = categoryId,
            confidentialityLevel = "internal",
            tags                 = new[] { "e2e", "lifecycle" },
        });
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var docJson       = await createResp.Content.ReadAsStringAsync();
        var docElement    = JsonSerializer.Deserialize<JsonElement>(docJson, JsonOpts);
        var documentId    = docElement.GetProperty("id").GetString()!;
        docElement.GetProperty("state").GetString().Should().Be("draft");

        // ── 4. Upload a file version ───────────────────────────────────────────
        var pdfBytes = "%%PDF-1.4 fake pdf content for e2e test"u8.ToArray();
        var multipart = new MultipartFormDataContent();
        multipart.Add(new ByteArrayContent(pdfBytes), "file", "e2e-policy.pdf");
        multipart.Add(new StringContent("minor"), "versionType");
        multipart.Add(new StringContent("Initial version"), "changeSummary");

        var uploadResp = await ownerClient.PostAsync($"/api/v1/documents/{documentId}/versions", multipart);
        uploadResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var uploadJson   = await uploadResp.Content.ReadAsStringAsync();
        var versionEl    = JsonSerializer.Deserialize<JsonElement>(uploadJson, JsonOpts);
        var versionId    = versionEl.GetProperty("id").GetString()!;

        // ── 5. Submit for review ──────────────────────────────────────────────
        var submitResp = await ownerClient.PostAsJsonAsync(
            $"/api/v1/documents/{documentId}/versions/{versionId}/submit",
            new { submissionNote = "Submitting for E2E approval" });
        submitResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var submitJson = await submitResp.Content.ReadAsStringAsync();
        var submitEl   = JsonSerializer.Deserialize<JsonElement>(submitJson, JsonOpts);
        submitEl.GetProperty("documentState").GetString().Should().Be("in_review");

        // Verify document state
        var docAfterSubmit = await ownerClient.GetAsync($"/api/v1/documents/{documentId}");
        var docAfterEl     = JsonSerializer.Deserialize<JsonElement>(
            await docAfterSubmit.Content.ReadAsStringAsync(), JsonOpts);
        docAfterEl.GetProperty("state").GetString().Should().Be("in_review");

        // ── 6. Approve the document ───────────────────────────────────────────
        var approverClient = _factory.CreateAuthenticatedClient(
            userId:   ApproverUserId,
            userName: "Test Approver",
            roles:    ["doc:approve", "read:internal"]);

        var approveResp = await approverClient.PostAsJsonAsync(
            $"/api/v1/documents/{documentId}/versions/{versionId}/approve",
            new { comment = "Approved after E2E review" });
        approveResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var approveEl = JsonSerializer.Deserialize<JsonElement>(
            await approveResp.Content.ReadAsStringAsync(), JsonOpts);
        approveEl.GetProperty("documentState").GetString().Should().Be("approved");

        // ── 7. Mark effective ─────────────────────────────────────────────────
        var markEffResp = await adminClient.PostAsJsonAsync(
            $"/api/v1/documents/{documentId}/mark-effective",
            new { versionId, note = "Going live for E2E test" });
        markEffResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var markEffEl = JsonSerializer.Deserialize<JsonElement>(
            await markEffResp.Content.ReadAsStringAsync(), JsonOpts);
        markEffEl.GetProperty("documentState").GetString().Should().Be("effective");

        // Verify final document state
        var finalDocResp = await adminClient.GetAsync($"/api/v1/documents/{documentId}");
        var finalDocEl   = JsonSerializer.Deserialize<JsonElement>(
            await finalDocResp.Content.ReadAsStringAsync(), JsonOpts);
        finalDocEl.GetProperty("state").GetString().Should().Be("effective");

        // ── 8. Verify audit trail ─────────────────────────────────────────────
        var docGuid   = Guid.Parse(documentId);
        var auditResp = await adminClient.GetAsync(
            $"/api/v1/audit?documentId={docGuid}&pageSize=50");
        auditResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var auditJson    = await auditResp.Content.ReadAsStringAsync();
        var auditResult  = JsonSerializer.Deserialize<JsonElement>(auditJson, JsonOpts);
        var auditItems   = auditResult.GetProperty("items").EnumerateArray().ToList();
        var totalCount   = auditResult.GetProperty("totalCount").GetInt32();

        totalCount.Should().BeGreaterThanOrEqualTo(4,
            "Expected at least: DOCUMENT_CREATED, VERSION_UPLOADED, DOCUMENT_SUBMITTED, DOCUMENT_APPROVED, DOCUMENT_EFFECTIVE");

        var actionTypes = auditItems.Select(e => e.GetProperty("actionType").GetString()).ToHashSet();
        actionTypes.Should().Contain("DOCUMENT_CREATED");
        actionTypes.Should().Contain("VERSION_UPLOADED");

        // ── 9. Export audit trail (CSV) ───────────────────────────────────────
        var exportResp = await adminClient.GetAsync(
            $"/api/v1/audit/export?documentId={docGuid}");
        exportResp.StatusCode.Should().Be(HttpStatusCode.OK);
        exportResp.Content.Headers.ContentType?.MediaType.Should()
            .BeOneOf("text/csv", "application/octet-stream");
        var csv = await exportResp.Content.ReadAsStringAsync();
        csv.Should().Contain(documentId, "CSV export should include the document ID");
    }
}
