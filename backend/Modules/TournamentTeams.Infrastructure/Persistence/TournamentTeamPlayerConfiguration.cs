using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TournamentTeams.Domain;

namespace TournamentTeams.Infrastructure.Persistence;

public sealed class TournamentTeamPlayerConfiguration : IEntityTypeConfiguration<TournamentTeamPlayer>
{
    public void Configure(EntityTypeBuilder<TournamentTeamPlayer> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("tournament_team_players");
        builder.HasKey(player => player.Id);
        builder.Property(player => player.Id).ValueGeneratedNever().HasColumnName("id");
        builder.Property(player => player.TournamentId).HasColumnName("tournament_id").IsRequired();
        builder.Property(player => player.TournamentTeamId).HasColumnName("tournament_team_id").IsRequired();
        builder.Property(player => player.PlayerId).HasColumnName("player_id").IsRequired();
        builder.Property(player => player.IsCaptain).HasColumnName("is_captain").IsRequired();
        builder.Property(player => player.TournamentPosition).HasColumnName("tournament_position").HasMaxLength(64);
        builder.Property(player => player.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.HasIndex(player => new { player.TournamentTeamId, player.PlayerId }).IsUnique();
        builder.HasIndex(player => new { player.TournamentId, player.PlayerId }).IsUnique();
    }
}
