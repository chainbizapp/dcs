using DCS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DCS.Infrastructure.Persistence.Configurations;

public class WorkflowStepInstanceConfiguration : IEntityTypeConfiguration<WorkflowStepInstance>
{
    public void Configure(EntityTypeBuilder<WorkflowStepInstance> builder)
    {
        builder.ToTable("workflow_step_instances");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnName("id");
        builder.Property(s => s.WorkflowInstanceId).HasColumnName("workflow_instance_id").IsRequired();
        builder.Property(s => s.StepId).HasColumnName("step_id").IsRequired();
        builder.Property(s => s.StepOrder).HasColumnName("step_order").IsRequired();
        builder.Property(s => s.State).HasColumnName("state")
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();
        builder.Property(s => s.StartedAt).HasColumnName("started_at");
        builder.Property(s => s.CompletedAt).HasColumnName("completed_at");

        builder.HasOne(s => s.WorkflowInstance).WithMany(w => w.StepInstances).HasForeignKey(s => s.WorkflowInstanceId);
        builder.HasOne(s => s.Step).WithMany().HasForeignKey(s => s.StepId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(s => s.ApprovalRecords).WithOne(a => a.StepInstance).HasForeignKey(a => a.StepInstanceId);

        builder.HasIndex(s => s.WorkflowInstanceId);
        builder.HasIndex(s => new { s.WorkflowInstanceId, s.StepOrder });
    }
}
