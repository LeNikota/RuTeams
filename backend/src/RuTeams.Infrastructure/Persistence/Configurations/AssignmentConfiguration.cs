using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RuTeams.Domain.Entities;

namespace RuTeams.Infrastructure.Persistence.Configurations;

public sealed class AssignmentConfiguration : IEntityTypeConfiguration<Assignment>
{
    public void Configure(EntityTypeBuilder<Assignment> builder)
    {
        builder.ToTable("Assignments");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Title).HasMaxLength(200).IsRequired();
        builder.Property(a => a.Description).HasMaxLength(10000).IsRequired();
        builder.Property(a => a.DeadlineUtc).HasColumnType("timestamptz");
        builder.Property(a => a.CreatedAtUtc).HasColumnType("timestamptz");
        builder.Property(a => a.UpdatedAtUtc).HasColumnType("timestamptz");

        builder.HasIndex(a => new { a.ChannelId, a.CreatedAtUtc });

        builder.HasOne(a => a.Channel)
            .WithMany(c => c.Assignments)
            .HasForeignKey(a => a.ChannelId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(a => a.Author)
            .WithMany()
            .HasForeignKey(a => a.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(a => a.Files)
            .WithOne(f => f.Assignment)
            .HasForeignKey(f => f.AssignmentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}