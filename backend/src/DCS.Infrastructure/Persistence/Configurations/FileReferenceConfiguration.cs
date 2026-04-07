using DCS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DCS.Infrastructure.Persistence.Configurations;

public class FileReferenceConfiguration : IEntityTypeConfiguration<FileReference>
{
    public void Configure(EntityTypeBuilder<FileReference> builder)
    {
        builder.ToTable("file_references");
        builder.HasKey(f => f.Id);
        builder.Property(f => f.Id).HasColumnName("id");
        builder.Property(f => f.VersionId).HasColumnName("version_id").IsRequired();
        builder.Property(f => f.StorageProvider).HasColumnName("storage_provider")
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();
        builder.Property(f => f.ObjectKey).HasColumnName("object_key").HasMaxLength(1000).IsRequired();
        builder.Property(f => f.FileName).HasColumnName("file_name").HasMaxLength(500).IsRequired();
        builder.Property(f => f.FileSizeBytes).HasColumnName("file_size_bytes").IsRequired();
        builder.Property(f => f.MimeType).HasColumnName("mime_type").HasMaxLength(200).IsRequired();
        builder.Property(f => f.ChecksumSha256).HasColumnName("checksum_sha256").HasMaxLength(64).IsRequired();
        builder.Property(f => f.Role).HasColumnName("role")
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired()
            .HasDefaultValue(DCS.Domain.Enums.FileRole.Source);
        builder.Property(f => f.UploadedBy).HasColumnName("uploaded_by").IsRequired();
        builder.Property(f => f.UploadedAt).HasColumnName("uploaded_at").IsRequired();

        builder.HasOne(f => f.Version).WithMany(v => v.FileReferences).HasForeignKey(f => f.VersionId).IsRequired(false);

        builder.HasIndex(f => f.VersionId);
        builder.HasIndex(f => f.ObjectKey);
    }
}
