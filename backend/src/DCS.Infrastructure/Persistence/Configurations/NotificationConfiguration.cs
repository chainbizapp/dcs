using DCS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DCS.Infrastructure.Persistence.Configurations;

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notifications");
        builder.HasKey(n => n.Id);
        builder.Property(n => n.Id).HasColumnName("id");
        builder.Property(n => n.RecipientId).HasColumnName("recipient_id").IsRequired();
        builder.Property(n => n.DocumentId).HasColumnName("document_id");
        builder.Property(n => n.EventType).HasColumnName("event_type").HasMaxLength(100).IsRequired();
        builder.Property(n => n.Title).HasColumnName("title").HasMaxLength(500).IsRequired();
        builder.Property(n => n.Message).HasColumnName("message").IsRequired();
        builder.Property(n => n.IsRead).HasColumnName("is_read").HasDefaultValue(false).IsRequired();
        builder.Property(n => n.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(n => n.ReadAt).HasColumnName("read_at");
        builder.Property(n => n.DismissedAt).HasColumnName("dismissed_at");

        builder.HasOne(n => n.Recipient).WithMany().HasForeignKey(n => n.RecipientId).IsRequired(false)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(n => new { n.RecipientId, n.IsRead });
        builder.HasIndex(n => n.CreatedAt);
        builder.HasIndex(n => n.DocumentId);
    }
}
