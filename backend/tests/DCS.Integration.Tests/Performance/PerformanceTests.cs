using System.Diagnostics;
using System.Net;
using DCS.Domain.Entities;
using DCS.Infrastructure.Persistence;
using DCS.Integration.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DCS.Integration.Tests.Performance;

/// <summary>
/// Performance validation tests (SC-002: list response < 2 000 ms on 100k rows).
/// Marked with the "Performance" category — excluded from normal CI runs.
/// Run explicitly with: dotnet test --filter Category=Performance
/// </summary>
[Collection("Api")]
[Trait("Category", "Performance")]
public class PerformanceTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public PerformanceTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task ListDocuments_100kRows_RespondsWithin2Seconds()
    {
        // ── Seed 100k documents ───────────────────────────────────────────────
        await SeedDocumentsAsync(count: 100_000);

        // ── Execute list query with filters ───────────────────────────────────
        var client = _factory.CreateAuthenticatedClient(
            roles: ["doc:create", "read:internal"]);

        var sw = Stopwatch.StartNew();
        var response = await client.GetAsync(
            "/api/v1/documents?state=draft&pageSize=25&page=1&sortBy=updatedAt&sortDir=desc");
        sw.Stop();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        sw.ElapsedMilliseconds.Should().BeLessThanOrEqualTo(2_000,
            $"SC-002 requires list response < 2 000 ms on 100k documents; " +
            $"actual: {sw.ElapsedMilliseconds} ms");
    }

    [Fact]
    public async Task SearchDocuments_FullTextQuery_RespondsWithin2Seconds()
    {
        // Relies on data already seeded by the test above (or seeds its own)
        await SeedDocumentsAsync(count: 100_000);

        var client = _factory.CreateAuthenticatedClient(
            roles: ["doc:create", "read:internal"]);

        var sw = Stopwatch.StartNew();
        var response = await client.GetAsync(
            "/api/v1/documents?q=policy&pageSize=25&page=1");
        sw.Stop();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        sw.ElapsedMilliseconds.Should().BeLessThanOrEqualTo(2_000,
            $"SC-002 requires full-text search < 2 000 ms on 100k documents; " +
            $"actual: {sw.ElapsedMilliseconds} ms");
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private async Task SeedDocumentsAsync(int count)
    {
        using var scope = _factory.Services.CreateScope();
        var db          = scope.ServiceProvider.GetRequiredService<DcsDbContext>();

        var existing = await db.Documents.IgnoreQueryFilters().CountAsync();
        if (existing >= count)
            return; // Already seeded

        // Get a seeded category ID
        var category = await db.DocumentCategories
                               .IgnoreQueryFilters()
                               .FirstOrDefaultAsync();

        if (category is null)
            throw new InvalidOperationException("No seeded categories found. Run DataSeeder first.");

        var actorId = Guid.Parse("00000000-0000-0000-0000-000000000099");

        const int batchSize = 1_000;
        var remaining       = count - existing;

        for (int batch = 0; batch < remaining; batch += batchSize)
        {
            var docs = Enumerable.Range(batch, Math.Min(batchSize, remaining - batch))
                .Select(i => Document.Create(
                    documentCode:        $"PERF-{existing + batch + i:D6}",
                    title:               $"Performance Test Policy {existing + batch + i}",
                    categoryId:          category.Id,
                    departmentId:        null,
                    ownerId:             actorId,
                    confidentialityLevel: "internal",
                    tags:                ["perf-test"],
                    effectiveDate:       null,
                    reviewDueDate:       DateOnly.FromDateTime(DateTime.UtcNow.AddYears(1)),
                    retentionMonths:     null,
                    createdBy:           actorId))
                .ToList();

            await db.Documents.AddRangeAsync(docs);
            await db.SaveChangesAsync();
        }
    }
}
