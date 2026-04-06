using DCS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DCS.Infrastructure.Persistence.Configurations;

public class WorkflowInstanceConfiguration : IEntityTypeConfiguration<WorkflowInstance>
{
    public void Configure(EntityTypeBuilder<WorkflowInstance> builder)
    {
        builder.ToTable("workflow_instances");
        builder.HasKey(w => w.Id);
        builder.Property(w => w.Id).HasColumnName("id");
        builder.Property(w => w.VersionId).HasColumnName("version_id").IsRequired();
        builder.Property(w => w.TemplateId).HasColumnName("template_id").IsRequired();
        builder.Property(w => w.CurrentStepOrder).HasColumnName("current_step_order");
        builder.Property(w => w.State).HasColumnName("state")
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();
        builder.Property(w => w.StartedAt).HasColumnName("started_at").IsRequired();
        builder.Property(w => w.CompletedAt).HasColumnName("completed_at");

        builder.HasOne(w => w.Version).WithMany().HasForeignKey(w => w.VersionId).IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(w => w.Template).WithMany().HasForeignKey(w => w.TemplateId).IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(w => w.StepInstances).WithOne(s => s.WorkflowInstance).HasForeignKey(s => s.WorkflowInstanceId);

        builder.HasIndex(w => w.VersionId);
        builder.HasIndex(w => w.State);
    }
}
