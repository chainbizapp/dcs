using DCS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DCS.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        builder.HasKey(u => u.Id);
        builder.Property(u => u.Id).HasColumnName("id");
        builder.Property(u => u.EntraSubject).HasColumnName("entra_subject").HasMaxLength(255).IsRequired();
        builder.Property(u => u.DisplayName).HasColumnName("display_name").HasMaxLength(255).IsRequired();
        builder.Property(u => u.Alias).HasColumnName("alias").HasMaxLength(255);
        builder.Property(u => u.Email).HasColumnName("email").HasMaxLength(255).IsRequired();
        builder.Property(u => u.Position).HasColumnName("position").HasMaxLength(150);
        builder.Property(u => u.PhoneNumber).HasColumnName("phone_number").HasMaxLength(50);
        builder.Property(u => u.NotificationEmail).HasColumnName("notification_email").HasMaxLength(255);
        builder.Property(u => u.AccountType).HasColumnName("account_type").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(u => u.DepartmentId).HasColumnName("department_id");
        builder.Property(u => u.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(u => u.LastLoginAt).HasColumnName("last_login_at");
        builder.Property(u => u.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(u => u.DeletedAt).HasColumnName("deleted_at");
        builder.Property(u => u.DeletedBy).HasColumnName("deleted_by");

        builder.HasIndex(u => u.EntraSubject).IsUnique().HasFilter("deleted_at IS NULL");
        builder.HasIndex(u => u.Email);
        builder.HasIndex(u => u.DepartmentId);
    }
}
