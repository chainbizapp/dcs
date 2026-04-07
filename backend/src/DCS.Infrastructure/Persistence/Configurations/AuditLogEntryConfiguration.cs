using DCS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DCS.Infrastructure.Persistence.Configurations;

public class AuditLogEntryConfiguration : IEntityTypeConfiguration<AuditLogEntry>
{
    public void Configure(EntityTypeBuilder<AuditLogEntry> builder)
    {
        builder.ToTable("audit_log_entries");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("id");
        builder.Property(a => a.ActorId).HasColumnName("actor_id");
        builder.Property(a => a.ActorDisplayName).HasColumnName("actor_display_name").HasMaxLength(256).IsRequired();
        builder.Property(a => a.ActionType).HasColumnName("action_type").HasMaxLength(100).IsRequired();
        builder.Property(a => a.ResourceType).HasColumnName("resource_type").HasMaxLength(100).IsRequired();
        builder.Property(a => a.ResourceId).HasColumnName("resource_id").IsRequired();
        builder.Property(a => a.ResourceName).HasColumnName("resource_name").HasMaxLength(500);
        builder.Property(a => a.BeforeState).HasColumnName("before_state").HasColumnType("jsonb");
        builder.Property(a => a.AfterState).HasColumnName("after_state").HasColumnType("jsonb");
        builder.Property(a => a.CorrelationId).HasColumnName("correlation_id").HasMaxLength(64).IsRequired();
        builder.Property(a => a.IpAddress).HasColumnName("ip_address").HasMaxLength(45);
        builder.Property(a => a.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(a => a.RetainUntil).HasColumnName("retain_until").IsRequired();

        // No FK constraint on ActorId — actor may be deleted; audit log must remain intact
        builder.HasIndex(a => a.ActorId);
        builder.HasIndex(a => a.ResourceId);
        builder.HasIndex(a => new { a.ResourceType, a.ResourceId });
        builder.HasIndex(a => a.CreatedAt);
        builder.HasIndex(a => a.RetainUntil);
        builder.HasIndex(a => a.CorrelationId);
    }
}
