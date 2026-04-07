using DCS.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace DCS.Integration.Tests.Infrastructure;

[Collection("Database")]
public class DbContextSeedTests(DatabaseFixture fixture)
{
    [Fact]
    public async Task MigrationsApply_SchemaContainsExpectedTables()
    {
        await using var db = fixture.CreateDbContext();

        // Verify key tables exist by querying them without error
        var userCount = await db.Users.CountAsync();
        var roleCount = await db.Roles.CountAsync();
        var docCount  = await db.Documents.CountAsync();

        userCount.Should().BeGreaterThanOrEqualTo(0);
        roleCount.Should().BeGreaterThanOrEqualTo(0);
        docCount.Should().BeGreaterThanOrEqualTo(0);
    }

    [Fact]
    public async Task DataSeeder_SeedsSystemRolesAndSettings()
    {
        await using var db = fixture.CreateDbContext();
        var mandatoryDocumentSeeder = new MandatoryDocumentSeeder(db, NullLogger<MandatoryDocumentSeeder>.Instance);
        var seeder = new DataSeeder(db, NullLogger<DataSeeder>.Instance, mandatoryDocumentSeeder);
        await seeder.SeedAsync();

        var roles = await db.Roles.IgnoreQueryFilters().ToListAsync();
        roles.Should().Contain(r => r.Name == "System Administrator");
        roles.Should().Contain(r => r.Name == "Approver");

        var settings = await db.SystemSettings.ToListAsync();
        settings.Should().Contain(s => s.Key == "storage.provider");
        settings.Should().Contain(s => s.Key == "audit.retention_months");
    }

    [Fact]
    public async Task SoftDeleteFilter_ExcludesSoftDeletedDocuments()
    {
        await using var db = fixture.CreateDbContext();

        // Seed a document then soft-delete it
        var dept = DCS.Domain.Entities.Department.Create("Test Dept", "TDEP", null, Guid.NewGuid());
        await db.Departments.AddAsync(dept);

        var category = DCS.Domain.Entities.DocumentCategory.Create(
            "Test Cat", "TCAT", null, null, null, Guid.NewGuid());
        await db.DocumentCategories.AddAsync(category);

        var owner = DCS.Domain.Entities.User.Create(
            "sub-test", "Test User", "test@example.com",
            DCS.Domain.Enums.AccountType.Organizational);
        await db.Users.AddAsync(owner);
        await db.SaveChangesAsync();

        var doc = DCS.Domain.Entities.Document.Create(
            "DOC-0001", "Test Document", category.Id,
            dept.Id, owner.Id, "Internal", [], null, null, null, owner.Id);
        await db.Documents.AddAsync(doc);
        await db.SaveChangesAsync();

        var beforeDelete = await db.Documents.CountAsync(d => d.Id == doc.Id);
        beforeDelete.Should().Be(1);

        doc.SoftDelete(owner.Id);
        db.Documents.Update(doc);
        await db.SaveChangesAsync();

        // Global query filter should hide soft-deleted record
        var afterDelete = await db.Documents.CountAsync(d => d.Id == doc.Id);
        afterDelete.Should().Be(0);

        // IgnoreQueryFilters should show it
        var withIgnore = await db.Documents.IgnoreQueryFilters().CountAsync(d => d.Id == doc.Id);
        withIgnore.Should().Be(1);
    }
}
