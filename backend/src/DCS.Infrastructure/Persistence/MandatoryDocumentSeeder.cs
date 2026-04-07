using DCS.Domain.Entities;
using DCS.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DCS.Infrastructure.Persistence;

public class MandatoryDocumentSeeder
{
    private readonly DcsDbContext _db;
    private readonly ILogger<MandatoryDocumentSeeder> _log;

    public MandatoryDocumentSeeder(DcsDbContext db, ILogger<MandatoryDocumentSeeder> log)
    {
        _db = db;
        _log = log;
    }

    private class UserSeed
    {
        public string Email { get; set; } = default!;
        public string DisplayName { get; set; } = default!;
        public string RoleName { get; set; } = default!;
    }

    private class DocumentSeed
    {
        public string Code { get; set; } = default!;
        public string Title { get; set; } = default!;
        public string Type { get; set; } = default!; // Category code
        public string Dept { get; set; } = default!; // Department code
        public string OwnerEmail { get; set; } = default!;
    }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        _log.LogInformation("Seeding mandatory users and documents...");

        // 1. Seed Users
        var userSeeds = new[]
        {
            new UserSeed { Email = "admin@example.com", DisplayName = "System Admin", RoleName = "System Administrator" },
            new UserSeed { Email = "ceo@example.com", DisplayName = "CEO", RoleName = "Approver" },
            new UserSeed { Email = "director@example.com", DisplayName = "Director", RoleName = "Approver" },
            new UserSeed { Email = "it-manager@example.com", DisplayName = "IT Manager", RoleName = "Document Owner" },
            new UserSeed { Email = "security-manager@example.com", DisplayName = "Security Manager", RoleName = "Reviewer" },
            new UserSeed { Email = "isms-manager@example.com", DisplayName = "ISMS Manager", RoleName = "Document Owner" },
            new UserSeed { Email = "risk-manager@example.com", DisplayName = "Risk Manager", RoleName = "Document Owner" }
        };

        var users = new Dictionary<string, User>();
        foreach (var seed in userSeeds)
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == seed.Email, ct);
            if (user == null)
            {
                // Note: EntraSubject is set to Email for easy mock matching in dev environment
                user = User.Create(seed.Email, seed.DisplayName, seed.Email, AccountType.Organizational);
                _db.Users.Add(user);
                
                // Assign role
                var role = await _db.Roles.FirstOrDefaultAsync(r => r.Name == seed.RoleName, ct);
                if (role != null)
                {
                    _db.UserRoles.Add(UserRole.Create(user.Id, role.Id, Guid.Empty));
                }
                _log.LogInformation("Created seed user: {Email} with role {Role}", seed.Email, seed.RoleName);
            }
            users[seed.Email] = user;
        }
        await _db.SaveChangesAsync(ct);

        // 2. Seed Documents
        var docSeeds = new[]
        {
            new DocumentSeed { Code = "POL-ISMS-001", Title = "Information Security Policy", Type = "POL", Dept = "ISMS", OwnerEmail = "it-manager@example.com" },
            new DocumentSeed { Code = "MAN-ISMS-002", Title = "ISMS Scope", Type = "MAN", Dept = "ISMS", OwnerEmail = "isms-manager@example.com" },
            new DocumentSeed { Code = "STD-RISK-001", Title = "Risk Assessment Methodology", Type = "STD", Dept = "RISK", OwnerEmail = "risk-manager@example.com" },
            new DocumentSeed { Code = "RPT-RISK-001", Title = "Risk Assessment Report", Type = "RPT", Dept = "RISK", OwnerEmail = "risk-manager@example.com" },
            new DocumentSeed { Code = "TMP-RISK-001", Title = "Risk Treatment Plan", Type = "TMP", Dept = "RISK", OwnerEmail = "risk-manager@example.com" },
            new DocumentSeed { Code = "MAN-ISMS-003", Title = "Statement of Applicability", Type = "MAN", Dept = "ISMS", OwnerEmail = "isms-manager@example.com" },
            new DocumentSeed { Code = "POL-ISMS-002", Title = "Information Security Objectives", Type = "POL", Dept = "ISMS", OwnerEmail = "isms-manager@example.com" }
        };

        var categories = await _db.DocumentCategories.ToDictionaryAsync(c => c.Code, ct);
        var departments = await _db.Departments.ToDictionaryAsync(d => d.Code, ct);

        foreach (var seed in docSeeds)
        {
            if (await _db.Documents.AnyAsync(d => d.DocumentCode == seed.Code, ct))
                continue;

            var category = categories[seed.Type];
            var department = departments[seed.Dept];
            var owner = users[seed.OwnerEmail];

            var doc = Document.Create(
                seed.Code,
                seed.Title,
                category.Id,
                department.Id,
                owner.Id,
                "internal",
                new[] { "mandatory", "seed" },
                null, null, null,
                owner.Id);

            _db.Documents.Add(doc);

            // Stage 1: Save document first to establish ID
            await _db.SaveChangesAsync(ct);

            // Stage 2: Create version and link it
            var version = DocumentVersion.Create(doc.Id, 1, 0, "Initial seed version", owner.Id);
            _db.DocumentVersions.Add(version);
            await _db.SaveChangesAsync(ct);

            // Stage 3: Link active version
            doc.SetActiveVersion(version.Id);
            await _db.SaveChangesAsync(ct);

            _log.LogInformation("Seeded mandatory document: {Code}", seed.Code);
        }
    }
}
