using DCS.Domain.Entities;
using DCS.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DCS.Infrastructure.Persistence.Configurations;

public class WorkflowStepConfiguration : IEntityTypeConfiguration<WorkflowStep>
{
    public void Configure(EntityTypeBuilder<WorkflowStep> builder)
    {
        builder.ToTable("workflow_steps");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnName("id");
        builder.Property(s => s.TemplateId).HasColumnName("template_id").IsRequired();
        builder.Property(s => s.StepOrder).HasColumnName("step_order").IsRequired();
        builder.Property(s => s.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
        builder.Property(s => s.RequiredRoleId).HasColumnName("required_role_id").IsRequired();
        builder.Property(s => s.QuorumType).HasColumnName("quorum_type")
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.HasOne(s => s.Template).WithMany(t => t.Steps).HasForeignKey(s => s.TemplateId).IsRequired(false);
        builder.HasOne(s => s.RequiredRole).WithMany().HasForeignKey(s => s.RequiredRoleId);

        builder.HasIndex(s => new { s.TemplateId, s.StepOrder }).IsUnique();
        builder.HasIndex(s => s.RequiredRoleId);
    }
}
