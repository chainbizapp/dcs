using DCS.Domain.Entities;
using DCS.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DCS.Infrastructure.Persistence.Configurations;

public class DocumentConfiguration : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> builder)
    {
        builder.ToTable("documents");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).HasColumnName("id");
        builder.Property(d => d.DocumentCode).HasColumnName("document_code").HasMaxLength(100).IsRequired();
        builder.Property(d => d.Title).HasColumnName("title").HasMaxLength(500).IsRequired();
        builder.Property(d => d.CategoryId).HasColumnName("category_id").IsRequired();
        builder.Property(d => d.DepartmentId).HasColumnName("department_id");
        builder.Property(d => d.OwnerId).HasColumnName("owner_id").IsRequired();
        builder.Property(d => d.ConfidentialityLevel).HasColumnName("confidentiality_level").HasMaxLength(50).IsRequired();
        builder.Property(d => d.Tags).HasColumnName("tags")
            .HasColumnType("text[]")
            .HasConversion(
                v => v,
                v => v ?? Array.Empty<string>())
            .Metadata.SetValueComparer(new Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer<string[]>(
                (c1, c2) => c1 != null && c2 != null && c1.SequenceEqual(c2),
                c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v.GetHashCode())),
                c => c.ToArray()));
        builder.Property(d => d.Metadata).HasColumnName("metadata").HasColumnType("jsonb").IsRequired();
        builder.Property(d => d.EffectiveDate).HasColumnName("effective_date");
        builder.Property(d => d.ReviewDueDate).HasColumnName("review_due_date");
        builder.Property(d => d.RetentionExpiresAt).HasColumnName("retention_expires_at");
        builder.Property(d => d.ActiveVersionId).HasColumnName("active_version_id");
        builder.Property(d => d.State).HasColumnName("state")
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();
        builder.Property(d => d.CreatedBy).HasColumnName("created_by").IsRequired();
        builder.Property(d => d.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(d => d.UpdatedAt).HasColumnName("updated_at").IsRequired();
        builder.Property(d => d.DeletedAt).HasColumnName("deleted_at");
        builder.Property(d => d.DeletedBy).HasColumnName("deleted_by");

        builder.HasOne(d => d.Category).WithMany().HasForeignKey(d => d.CategoryId).IsRequired(false);
        builder.HasOne(d => d.Department).WithMany().HasForeignKey(d => d.DepartmentId).IsRequired(false);
        builder.HasOne(d => d.Owner).WithMany().HasForeignKey(d => d.OwnerId).IsRequired(false);
        builder.HasOne(d => d.ActiveVersion).WithMany().HasForeignKey(d => d.ActiveVersionId).IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(d => d.Versions).WithOne(v => v.Document).HasForeignKey(v => v.DocumentId);

        builder.HasIndex(d => d.DocumentCode).IsUnique().HasFilter("deleted_at IS NULL");
        builder.HasIndex(d => d.State);
        builder.HasIndex(d => d.CategoryId);
        builder.HasIndex(d => d.OwnerId);
        builder.HasIndex(d => d.DepartmentId);
        builder.HasIndex(d => d.ReviewDueDate);
        builder.HasIndex(d => d.RetentionExpiresAt);
    }
}
