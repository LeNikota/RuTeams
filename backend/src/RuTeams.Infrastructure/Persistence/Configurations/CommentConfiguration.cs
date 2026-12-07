using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RuTeams.Domain.Entities;

namespace RuTeams.Infrastructure.Persistence.Configurations;

public sealed class CommentConfiguration : IEntityTypeConfiguration<Comment>
{
    public void Configure(EntityTypeBuilder<Comment> builder)
    {
        builder.ToTable("Comments");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Content).HasMaxLength(2000).IsRequired();
        builder.Property(c => c.CreatedAtUtc).HasColumnType("timestamptz");
        builder.Property(c => c.UpdatedAtUtc).HasColumnType("timestamptz");

        builder.ToTable(t => t.HasCheckConstraint(
            "CK_Comments_ExactlyOneParent",
            "(\"PostId\" IS NOT NULL AND \"AssignmentId\" IS NULL) OR (\"PostId\" IS NULL AND \"AssignmentId\" IS NOT NULL)"));

        builder.HasOne(c => c.Post)
            .WithMany(p => p.Comments)
            .HasForeignKey(c => c.PostId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(c => c.Assignment)
            .WithMany(a => a.Comments)
            .HasForeignKey(c => c.AssignmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(c => c.Author)
            .WithMany()
            .HasForeignKey(c => c.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(c => c.Files)
            .WithOne(f => f.Comment)
            .HasForeignKey(f => f.CommentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}