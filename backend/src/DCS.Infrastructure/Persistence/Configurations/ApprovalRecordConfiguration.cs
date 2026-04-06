using DCS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DCS.Infrastructure.Persistence.Configurations;

public class ApprovalRecordConfiguration : IEntityTypeConfiguration<ApprovalRecord>
{
    public void Configure(EntityTypeBuilder<ApprovalRecord> builder)
    {
        builder.ToTable("approval_records");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("id");
        builder.Property(a => a.StepInstanceId).HasColumnName("step_instance_id").IsRequired();
        builder.Property(a => a.ActorId).HasColumnName("actor_id").IsRequired();
        builder.Property(a => a.Action).HasColumnName("action")
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();
        builder.Property(a => a.Comment).HasColumnName("comment");
        builder.Property(a => a.CreatedAt).HasColumnName("created_at").IsRequired();

        builder.HasOne(a => a.StepInstance).WithMany(s => s.ApprovalRecords).HasForeignKey(a => a.StepInstanceId);
        builder.HasOne(a => a.Actor).WithMany().HasForeignKey(a => a.ActorId).IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => a.StepInstanceId);
        builder.HasIndex(a => a.ActorId);
    }
}
