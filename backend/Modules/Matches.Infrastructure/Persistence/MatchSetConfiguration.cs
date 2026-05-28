using Matches.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Matches.Infrastructure.Persistence;

public sealed class MatchSetConfiguration : IEntityTypeConfiguration<MatchSet>
{
    public void Configure(EntityTypeBuilder<MatchSet> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("match_sets");
        builder.HasKey(set => set.Id);
        builder.Property(set => set.Id).ValueGeneratedNever().HasColumnName("id");
        builder.Property(set => set.MatchId).HasColumnName("match_id").IsRequired();
        builder.Property(set => set.SetNumber).HasColumnName("set_number").IsRequired();
        builder.Property(set => set.HomePoints).HasColumnName("home_points").IsRequired();
        builder.Property(set => set.AwayPoints).HasColumnName("away_points").IsRequired();
        builder.HasIndex(set => new { set.MatchId, set.SetNumber }).IsUnique();
    }
}
