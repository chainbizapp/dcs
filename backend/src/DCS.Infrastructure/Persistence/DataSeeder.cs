using DCS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DCS.Infrastructure.Persistence;

/// <summary>
/// Seeds essential system data: built-in roles and default system settings.
/// Idempotent — safe to run on every startup.
/// </summary>
public class DataSeeder
{
    private readonly DcsDbContext _db;
    private readonly ILogger<DataSeeder> _log;
    private readonly MandatoryDocumentSeeder _mandatoryDocumentSeeder;

    public DataSeeder(DcsDbContext db, ILogger<DataSeeder> log, MandatoryDocumentSeeder mandatoryDocumentSeeder)
    {
        _db  = db;
        _log = log;
        _mandatoryDocumentSeeder = mandatoryDocumentSeeder;
    }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        await _db.Database.MigrateAsync(ct);
        await SeedRolesAsync(ct);
        await _db.SaveChangesAsync(ct); // Save roles so workflows can find them

        await SeedSystemSettingsAsync(ct);
        await SeedWorkflowTemplatesAsync(ct);
        await SeedCategoriesAsync(ct);
        await SeedDepartmentsAsync(ct);
        await _db.SaveChangesAsync(ct);

        await _mandatoryDocumentSeeder.SeedAsync(ct);

        _log.LogInformation("Database seeding complete.");
    }

    // ------------------------------------------------------------------ roles

    private static readonly (string Name, string Description, IReadOnlyList<string> Permissions)[] SystemRoles =
    [
        ("System Administrator",
         "Full system access",
         ["admin:all", "read:restricted", "doc:create", "doc:edit", "doc:delete",
          "doc:approve", "doc:review", "audit:view", "audit:export", "user:manage",
          "role:manage", "settings:manage"]),

        ("Document Controller",
         "Manages document lifecycle and categories",
         ["read:restricted", "doc:create", "doc:edit", "doc:submit", "doc:obsolete",
          "doc:delete", "audit:view", "audit:export"]),

        ("Document Owner",
         "Creates and owns documents",
         ["read:confidential", "doc:create", "doc:edit", "doc:submit", "doc:delete"]),

        ("Reviewer",
         "Reviews documents before approval",
         ["read:internal", "doc:review"]),

        ("Approver",
         "Approves or rejects document versions",
         ["read:confidential", "doc:approve"]),

        ("Reader",
         "Read-only access to non-restricted documents",
         ["read:internal"]),
    ];

    private async Task SeedRolesAsync(CancellationToken ct)
    {
        var existingRoles = await _db.Roles
                                     .IgnoreQueryFilters()
                                     .ToListAsync(ct);

        var systemUserId = Guid.Empty; // seeder identity

        foreach (var (name, description, permissions) in SystemRoles)
        {
            var existing = existingRoles.FirstOrDefault(r => r.Name == name);
            if (existing is not null)
            {
                // Update existing role permissions if they've changed
                var currentPerms = existing.Permissions.ToHashSet();
                var targetPerms = permissions.ToHashSet();

                if (!currentPerms.SetEquals(targetPerms) || string.IsNullOrEmpty(existing.NormalizedName))
                {
                    existing.Update(name, description, permissions.ToList());
                    _log.LogInformation("Updated role: {Role} (Refilled NormalizedName or permissions)", name);
                }
                continue;
            }

            var role = Role.Create(name, description, permissions.ToList(), systemUserId);
            await _db.Roles.AddAsync(role, ct);
            _log.LogInformation("Seeding role: {Role}", name);
        }
    }

    // --------------------------------------------------------- system settings

    private static readonly (string Key, string Value, string Description)[] DefaultSettings =
    [
        ("storage.provider",          "S3",  "Active storage provider: S3 or SharePoint"),
        ("audit.retention_months",    "24",  "Minimum audit log retention in months"),
        ("workflow.default_sla_days", "5",   "Default SLA days for each approval step"),
        ("review.reminder_days",      "30",  "Days before review due date to send reminder"),
        ("notification.email.enabled","true","Enable email notifications"),
    ];

    private async Task SeedSystemSettingsAsync(CancellationToken ct)
    {
        var existingKeys = await _db.SystemSettings
                                    .Select(s => s.Key)
                                    .ToHashSetAsync(ct);

        foreach (var (key, value, description) in DefaultSettings)
        {
            if (existingKeys.Contains(key))
                continue;

            var setting = SystemSetting.Create(key, value, description);
            await _db.SystemSettings.AddAsync(setting, ct);
            _log.LogInformation("Seeding system setting: {Key} = {Value}", key, value);
        }
    }

    // ------------------------------------------------------------- workflows

    private async Task SeedWorkflowTemplatesAsync(CancellationToken ct)
    {
        if (await _db.WorkflowTemplates.AnyAsync(t => t.Name == "Standard Document Workflow", ct))
            return;

        var systemUserId = Guid.Empty;
        var template = WorkflowTemplate.Create(
            "Standard Document Workflow",
            "Initial review by a peer followed by official approval.",
            systemUserId);

        await _db.WorkflowTemplates.AddAsync(template, ct);

        // Find roles for steps
        var reviewerRole = await _db.Roles.FirstAsync(r => r.Name == "Reviewer", ct);
        var approverRole = await _db.Roles.FirstAsync(r => r.Name == "Approver", ct);

        var step1 = WorkflowStep.Create(template.Id, 1, "Department Review", reviewerRole.Id, DCS.Domain.Enums.QuorumType.AnyOne);
        var step2 = WorkflowStep.Create(template.Id, 2, "Official Approval", approverRole.Id, DCS.Domain.Enums.QuorumType.AnyOne);

        await _db.WorkflowSteps.AddRangeAsync([step1, step2], ct);
        _log.LogInformation("Seeding workflow template: {Template}", template.Name);

        // Save changes immediately so categories can find the template ID
        await _db.SaveChangesAsync(ct);
    }

    // ---------------------------------------------------------------- categories

    private static readonly (string Code, string Name)[] DefaultCategories =
    [
        ("POL",   "Policy"),
        ("SOP",   "Standard Operating Procedure"),
        ("WI",    "Work Instruction"),
        ("STD",   "Standard"),
        ("FRM",   "Form"),
        ("TMP",   "Template"),
        ("REC",   "Record"),
        ("RPT",   "Report"),
        ("MAN",   "Manual"),
        ("GUIDE", "Guideline"),
    ];

    private async Task SeedCategoriesAsync(CancellationToken ct)
    {
        var existingCodes = await _db.DocumentCategories
                                     .IgnoreQueryFilters()
                                     .Select(c => c.Code)
                                     .ToHashSetAsync(ct);

        var systemUserId = Guid.Empty;
        var defaultTemplate = await _db.WorkflowTemplates
                                       .FirstOrDefaultAsync(t => t.Name == "Standard Document Workflow", ct);

        foreach (var (code, name) in DefaultCategories)
        {
            var existing = await _db.DocumentCategories
                                    .IgnoreQueryFilters()
                                    .FirstOrDefaultAsync(c => c.Code == code, ct);

            if (existing is not null)
            {
                // Update existing category to have the default template if it's missing
                if (existing.WorkflowTemplateId == null && defaultTemplate != null)
                {
                    existing.Update(existing.Name, existing.Code, existing.Description, defaultTemplate.Id, existing.RetentionMonths);
                    _log.LogInformation("Updated Category {Code} with Workflow Template", code);
                }
                continue;
            }

            Guid? templateId = defaultTemplate?.Id;
            var category = DocumentCategory.Create(name, code, $"System default {name}", templateId, null, systemUserId);
            await _db.DocumentCategories.AddAsync(category, ct);
            _log.LogInformation("Seeding category: {Code} ({Name})", code, name);
        }
    }

    // --------------------------------------------------------------- departments

    private static readonly (string Code, string Name)[] DefaultDepartments =
    [
        ("ISMS",   "Information Security Management System"),
        ("RISK",   "Risk Management"),
        ("ASSET",  "Asset Management"),
        ("SEC",    "Security / Information Security"),
        ("IT",     "IT Operations / Infrastructure"),
        ("DEV",    "Development / SDLC"),
        ("DATA",   "Data / Privacy"),
        ("VENDOR", "Vendor / Supplier Management"),
        ("BCP",    "Business Continuity"),
        ("DR",     "Disaster Recovery"),
    ];

    private async Task SeedDepartmentsAsync(CancellationToken ct)
    {
        var existingCodes = await _db.Departments
                                     .IgnoreQueryFilters()
                                     .Select(d => d.Code)
                                     .ToHashSetAsync(ct);

        var systemUserId = Guid.Empty;

        foreach (var (code, name) in DefaultDepartments)
        {
            if (existingCodes.Contains(code))
                continue;

            var department = Department.Create(name, code, $"System default {name}", systemUserId);
            await _db.Departments.AddAsync(department, ct);
            _log.LogInformation("Seeding department: {Code} ({Name})", code, name);
        }
    }
}
