using System.Reflection;
using DCS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace DCS.Infrastructure.Persistence;

public class DcsDbContext : DbContext
{
    public DcsDbContext(DbContextOptions<DcsDbContext> options) : base(options) { }

    public DbSet<User>                 Users               => Set<User>();
    public DbSet<Role>                 Roles               => Set<Role>();
    public DbSet<UserRole>             UserRoles           => Set<UserRole>();
    public DbSet<Department>           Departments         => Set<Department>();
    public DbSet<DocumentCategory>     DocumentCategories  => Set<DocumentCategory>();
    public DbSet<WorkflowTemplate>     WorkflowTemplates   => Set<WorkflowTemplate>();
    public DbSet<WorkflowStep>         WorkflowSteps       => Set<WorkflowStep>();
    public DbSet<Document>             Documents           => Set<Document>();
    public DbSet<DocumentVersion>      DocumentVersions    => Set<DocumentVersion>();
    public DbSet<FileReference>        FileReferences      => Set<FileReference>();
    public DbSet<WorkflowInstance>     WorkflowInstances   => Set<WorkflowInstance>();
    public DbSet<WorkflowStepInstance> WorkflowStepInstances => Set<WorkflowStepInstance>();
    public DbSet<ApprovalRecord>       ApprovalRecords     => Set<ApprovalRecord>();
    public DbSet<AuditLogEntry>        AuditLogEntries     => Set<AuditLogEntry>();
    public DbSet<Notification>         Notifications       => Set<Notification>();
    public DbSet<SystemSetting>        SystemSettings      => Set<SystemSetting>();
    public DbSet<DocumentSequence>     DocumentSequences   => Set<DocumentSequence>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply all IEntityTypeConfiguration<T> classes from this assembly
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

        // Composite key for DocumentSequence
        modelBuilder.Entity<DocumentSequence>(builder =>
        {
            builder.HasKey(s => new { s.CategoryId, s.DepartmentId });
            builder.HasOne(s => s.Category).WithMany().HasForeignKey(s => s.CategoryId).IsRequired(false);
            builder.HasOne(s => s.Department).WithMany().HasForeignKey(s => s.DepartmentId).IsRequired(false);
        });

        // Global soft-delete query filters
        modelBuilder.Entity<User>()            .HasQueryFilter(e => e.DeletedAt == null);
        modelBuilder.Entity<Department>()      .HasQueryFilter(e => e.DeletedAt == null);
        modelBuilder.Entity<DocumentCategory>().HasQueryFilter(e => e.DeletedAt == null);
        modelBuilder.Entity<WorkflowTemplate>().HasQueryFilter(e => e.DeletedAt == null);
        modelBuilder.Entity<Document>()        .HasQueryFilter(e => e.DeletedAt == null);
        modelBuilder.Entity<DocumentVersion>() .HasQueryFilter(e => e.DeletedAt == null);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        // Intercept hard deletes and convert to soft deletes for supported entities
        foreach (var entry in ChangeTracker.Entries().Where(e => e.State == EntityState.Deleted))
        {
            switch (entry.Entity)
            {
                case User u:
                    entry.State = EntityState.Modified;
                    u.Deactivate(Guid.Empty); // caller should set proper deletedBy before save
                    break;
                case Department d:
                    entry.State = EntityState.Modified;
                    d.Delete(Guid.Empty);
                    break;
                case DocumentCategory c:
                    entry.State = EntityState.Modified;
                    c.Delete(Guid.Empty);
                    break;
                case WorkflowTemplate wt:
                    entry.State = EntityState.Modified;
                    wt.Delete();
                    break;
                case Document doc:
                    entry.State = EntityState.Modified;
                    doc.SoftDelete(Guid.Empty);
                    break;
            }
        }

        return await base.SaveChangesAsync(ct);
    }
}
