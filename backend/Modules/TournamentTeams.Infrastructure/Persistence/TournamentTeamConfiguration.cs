using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TournamentTeams.Domain;

namespace TournamentTeams.Infrastructure.Persistence;

public sealed class TournamentTeamConfiguration : IEntityTypeConfiguration<TournamentTeam>
{
    public void Configure(EntityTypeBuilder<TournamentTeam> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("tournament_teams");
        builder.HasKey(team => team.Id);
        builder.Property(team => team.Id).ValueGeneratedNever().HasColumnName("id");
        builder.Property(team => team.TournamentId).HasColumnName("tournament_id").IsRequired();
        builder.Property(team => team.Name).HasColumnName("name").HasMaxLength(160).IsRequired();
        builder.Property(team => team.CaptainPlayerId).HasColumnName("captain_player_id");
        builder.Property(team => team.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(64).IsRequired();
        builder.Property(team => team.PaymentStatus).HasColumnName("payment_status").HasConversion<string>().HasMaxLength(64).IsRequired();
        builder.Property(team => team.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(team => team.UpdatedAt).HasColumnName("updated_at").IsRequired();
        builder.HasIndex(team => new { team.TournamentId, team.Name }).IsUnique();
    }
}
