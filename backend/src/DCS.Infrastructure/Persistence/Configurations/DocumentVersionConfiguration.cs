using DCS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DCS.Infrastructure.Persistence.Configurations;

public class DocumentVersionConfiguration : IEntityTypeConfiguration<DocumentVersion>
{
    public void Configure(EntityTypeBuilder<DocumentVersion> builder)
    {
        builder.ToTable("document_versions");
        builder.HasKey(v => v.Id);
        builder.Property(v => v.Id).HasColumnName("id");
        builder.Property(v => v.DocumentId).HasColumnName("document_id").IsRequired();
        builder.Property(v => v.VersionMajor).HasColumnName("version_major").IsRequired();
        builder.Property(v => v.VersionMinor).HasColumnName("version_minor").IsRequired();
        builder.Property(v => v.State).HasColumnName("state")
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();
        builder.Property(v => v.ChangeSummary).HasColumnName("change_summary");
        builder.Property(v => v.WorkflowInstanceId).HasColumnName("workflow_instance_id");
        builder.Property(v => v.CreatedBy).HasColumnName("created_by").IsRequired();
        builder.Property(v => v.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(v => v.DeletedAt).HasColumnName("deleted_at");

        builder.Ignore(v => v.VersionLabel);

        builder.HasOne(v => v.Document).WithMany(d => d.Versions).HasForeignKey(v => v.DocumentId);
        builder.HasOne(v => v.WorkflowInstance).WithMany().HasForeignKey(v => v.WorkflowInstanceId).IsRequired(false);
        builder.HasMany(v => v.FileReferences).WithOne(f => f.Version).HasForeignKey(f => f.VersionId);

        builder.HasIndex(v => v.DocumentId);
        builder.HasIndex(v => new { v.DocumentId, v.VersionMajor, v.VersionMinor })
            .IsUnique()
            .HasFilter("deleted_at IS NULL");
        builder.HasIndex(v => v.State);
    }
}
