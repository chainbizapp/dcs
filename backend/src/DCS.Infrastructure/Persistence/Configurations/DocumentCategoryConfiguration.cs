using DCS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DCS.Infrastructure.Persistence.Configurations;

public class DocumentCategoryConfiguration : IEntityTypeConfiguration<DocumentCategory>
{
    public void Configure(EntityTypeBuilder<DocumentCategory> builder)
    {
        builder.ToTable("document_categories");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("id");
        builder.Property(c => c.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
        builder.Property(c => c.Description).HasColumnName("description");
        builder.Property(c => c.WorkflowTemplateId).HasColumnName("workflow_template_id");
        builder.Property(c => c.RetentionMonths).HasColumnName("retention_months");
        builder.Property(c => c.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(c => c.CreatedBy).HasColumnName("created_by").IsRequired();
        builder.Property(c => c.DeletedAt).HasColumnName("deleted_at");
        builder.Property(c => c.DeletedBy).HasColumnName("deleted_by");

        builder.HasOne(c => c.WorkflowTemplate).WithMany().HasForeignKey(c => c.WorkflowTemplateId).IsRequired(false);
        builder.HasIndex(c => c.Name).IsUnique().HasFilter("deleted_at IS NULL");
        builder.HasIndex(c => c.WorkflowTemplateId);
    }
}
