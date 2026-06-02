using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TournamentTeams.Domain;

namespace TournamentTeams.Infrastructure.Persistence;

public sealed class TournamentTeamJoinRequestConfiguration : IEntityTypeConfiguration<TournamentTeamJoinRequest>
{
    public void Configure(EntityTypeBuilder<TournamentTeamJoinRequest> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("tournament_team_join_requests");
        builder.HasKey(request => request.Id);
        builder.Property(request => request.Id).ValueGeneratedNever().HasColumnName("id");
        builder.Property(request => request.TournamentId).HasColumnName("tournament_id").IsRequired();
        builder.Property(request => request.TournamentTeamId).HasColumnName("tournament_team_id").IsRequired();
        builder.Property(request => request.PlayerId).HasColumnName("player_id").IsRequired();
        builder.Property(request => request.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(64).IsRequired();
        builder.Property(request => request.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(request => request.UpdatedAt).HasColumnName("updated_at").IsRequired();
        builder.HasIndex(request => new { request.TournamentTeamId, request.PlayerId, request.Status });
        builder.HasIndex(request => new { request.TournamentId, request.PlayerId, request.Status });
    }
}
