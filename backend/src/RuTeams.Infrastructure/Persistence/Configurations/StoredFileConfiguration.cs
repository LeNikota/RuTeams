using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RuTeams.Domain.Entities;

namespace RuTeams.Infrastructure.Persistence.Configurations;

public sealed class StoredFileConfiguration : IEntityTypeConfiguration<StoredFile>
{
    public void Configure(EntityTypeBuilder<StoredFile> builder)
    {
        builder.ToTable("StoredFiles");

        builder.HasKey(f => f.Id);

        builder.Property(f => f.OriginalName).HasMaxLength(255).IsRequired();
        builder.Property(f => f.StorageName).HasMaxLength(100).IsRequired();
        builder.Property(f => f.RelativePath).HasMaxLength(500).IsRequired();
        builder.Property(f => f.ContentType).HasMaxLength(150).IsRequired();
        builder.Property(f => f.CreatedAtUtc).HasColumnType("timestamptz");

        builder.HasIndex(f => f.StorageName).IsUnique();

        builder.ToTable(t => t.HasCheckConstraint(
            "CK_StoredFiles_AtMostOneOwner",
            "(CASE WHEN \"PostId\" IS NULL THEN 0 ELSE 1 END + CASE WHEN \"AssignmentId\" IS NULL THEN 0 ELSE 1 END + CASE WHEN \"CommentId\" IS NULL THEN 0 ELSE 1 END + CASE WHEN \"SubmissionId\" IS NULL THEN 0 ELSE 1 END) <= 1"));

        builder.HasOne(f => f.UploadedBy)
            .WithMany()
            .HasForeignKey(f => f.UploadedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(f => f.Post)
            .WithMany(p => p.Files)
            .HasForeignKey(f => f.PostId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(f => f.Assignment)
            .WithMany(a => a.Files)
            .HasForeignKey(f => f.AssignmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(f => f.Comment)
            .WithMany(c => c.Files)
            .HasForeignKey(f => f.CommentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(f => f.Submission)
            .WithMany(s => s.Files)
            .HasForeignKey(f => f.SubmissionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}