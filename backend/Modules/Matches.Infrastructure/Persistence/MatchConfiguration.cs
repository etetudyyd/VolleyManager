using Matches.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Matches.Infrastructure.Persistence;

public sealed class MatchConfiguration : IEntityTypeConfiguration<Match>
{
    public void Configure(EntityTypeBuilder<Match> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("matches");
        builder.HasKey(match => match.Id);
        builder.Property(match => match.Id).ValueGeneratedNever().HasColumnName("id");
        builder.Property(match => match.TournamentId).HasColumnName("tournament_id").IsRequired();
        builder.Property(match => match.HomeTournamentTeamId).HasColumnName("home_tournament_team_id");
        builder.Property(match => match.AwayTournamentTeamId).HasColumnName("away_tournament_team_id");
        builder.Property(match => match.ScheduledAt).HasColumnName("scheduled_at");
        builder.Property(match => match.Court).HasColumnName("court").HasMaxLength(120);
        builder.Property(match => match.Stage).HasColumnName("stage").HasConversion<string>().HasMaxLength(64).IsRequired();
        builder.Property(match => match.RoundNumber).HasColumnName("round_number");
        builder.Property(match => match.BracketPosition).HasColumnName("bracket_position");
        builder.Property(match => match.HomePlaceholder).HasColumnName("home_placeholder").HasMaxLength(120);
        builder.Property(match => match.AwayPlaceholder).HasColumnName("away_placeholder").HasMaxLength(120);
        builder.Property(match => match.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(64).IsRequired();
        builder.Property(match => match.HomeSetsWon).HasColumnName("home_sets_won").IsRequired();
        builder.Property(match => match.AwaySetsWon).HasColumnName("away_sets_won").IsRequired();
        builder.Property(match => match.WinnerTournamentTeamId).HasColumnName("winner_tournament_team_id");
        builder.Property(match => match.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(match => match.UpdatedAt).HasColumnName("updated_at").IsRequired();
        builder.HasMany(match => match.Sets).WithOne().HasForeignKey(set => set.MatchId);
        builder.Navigation(match => match.Sets).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasIndex(match => new { match.TournamentId, match.ScheduledAt });
    }
}
