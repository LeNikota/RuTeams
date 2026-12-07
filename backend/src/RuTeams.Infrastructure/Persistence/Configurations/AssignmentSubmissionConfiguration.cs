using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RuTeams.Domain.Entities;

namespace RuTeams.Infrastructure.Persistence.Configurations;

public sealed class AssignmentSubmissionConfiguration : IEntityTypeConfiguration<AssignmentSubmission>
{
    public void Configure(EntityTypeBuilder<AssignmentSubmission> builder)
    {
        builder.ToTable("AssignmentSubmissions");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(s => s.StatusBeforeReview).HasConversion<string>().HasMaxLength(20);
        builder.Property(s => s.Comment).HasMaxLength(2000);
        builder.Property(s => s.ReviewComment).HasMaxLength(2000);
        builder.Property(s => s.SubmittedAtUtc).HasColumnType("timestamptz");
        builder.Property(s => s.UpdatedAtUtc).HasColumnType("timestamptz");
        builder.Property(s => s.ReviewedAtUtc).HasColumnType("timestamptz");

        builder.HasIndex(s => new { s.AssignmentId, s.StudentId }).IsUnique();
        builder.HasIndex(s => new { s.AssignmentId, s.Status });

        builder.ToTable(t => t.HasCheckConstraint(
            "CK_AssignmentSubmissions_Grade",
            "\"Grade\" IS NULL OR (\"Grade\" >= 1 AND \"Grade\" <= 5)"));

        builder.HasOne(s => s.Assignment)
            .WithMany(a => a.Submissions)
            .HasForeignKey(s => s.AssignmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(s => s.Student)
            .WithMany()
            .HasForeignKey(s => s.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(s => s.Files)
            .WithOne(f => f.Submission)
            .HasForeignKey(f => f.SubmissionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}