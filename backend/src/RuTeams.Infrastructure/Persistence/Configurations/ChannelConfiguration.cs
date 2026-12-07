using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RuTeams.Domain.Entities;

namespace RuTeams.Infrastructure.Persistence.Configurations;

public sealed class ChannelConfiguration : IEntityTypeConfiguration<Channel>
{
    public void Configure(EntityTypeBuilder<Channel> builder)
    {
        builder.ToTable("Channels");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name).HasMaxLength(100).IsRequired();
        builder.Property(c => c.NameNormalized).HasMaxLength(100).IsRequired();
        builder.Property(c => c.CreatedAtUtc).HasColumnType("timestamptz");

        builder.HasIndex(c => new { c.TeamId, c.NameNormalized }).IsUnique();
        builder.HasIndex(c => c.TeamId);

        builder.HasOne(c => c.Team)
            .WithMany(t => t.Channels)
            .HasForeignKey(c => c.TeamId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}