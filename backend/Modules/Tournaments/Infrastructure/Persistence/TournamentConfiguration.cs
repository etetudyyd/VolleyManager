using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tournaments.Domain;
using Tournaments.Domain.VOs;
using TournamentSlug = Tournaments.Domain.VOs.TournamentSlug;

namespace Tournaments.Infrastructure.Persistence;

public sealed class TournamentConfiguration : IEntityTypeConfiguration<Tournament>
{
    public void Configure(EntityTypeBuilder<Tournament> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("tournaments");

        builder.HasKey(tournament => tournament.Id);

        builder.Property(tournament => tournament.Id)
            .ValueGeneratedNever()
            .HasColumnName("id");

        builder.Property(tournament => tournament.Title)
            .HasConversion(title => title.Value, value => TournamentTitle.FromDatabase(value))
            .HasColumnName("title")
            .HasMaxLength(TournamentTitle.MAX_LENGTH)
            .IsRequired();

        builder.Property(tournament => tournament.Slug)
            .HasConversion(slug => slug.Value, value => TournamentSlug.FromDatabase(value))
            .HasColumnName("slug")
            .HasMaxLength(TournamentSlug.MAX_LENGTH)
            .IsRequired();

        builder.HasIndex(tournament => tournament.Slug)
            .IsUnique();

        builder.Property(tournament => tournament.Description)
            .HasColumnName("description")
            .HasMaxLength(4000);

        builder.Property(tournament => tournament.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(tournament => tournament.StartsAt)
            .HasColumnName("starts_at")
            .IsRequired();

        builder.Property(tournament => tournament.EndsAt)
            .HasColumnName("ends_at")
            .IsRequired();

        builder.Property(tournament => tournament.RegistrationDeadline)
            .HasColumnName("registration_deadline")
            .IsRequired();

        builder.Property(tournament => tournament.TimeZone)
            .HasConversion(timeZone => timeZone.Value, value => TournamentTimeZone.FromDatabase(value))
            .HasColumnName("timezone")
            .HasMaxLength(TournamentTimeZone.MAX_LENGTH)
            .IsRequired();

        builder.Property(tournament => tournament.MaxTeams)
            .HasConversion(maxTeams => maxTeams.Value, value => TournamentTeamLimit.FromDatabase(value))
            .HasColumnName("max_teams")
            .IsRequired();

        builder.Property(tournament => tournament.MaxPlayersPerTeam)
            .HasConversion(maxPlayers => maxPlayers.Value, value => TournamentRosterLimit.FromDatabase(value))
            .HasColumnName("max_players_per_team")
            .IsRequired();

        builder.Property(tournament => tournament.RegistrationFee)
            .HasConversion(fee => fee.Value, value => RegistrationFee.FromDatabase(value))
            .HasColumnName("registration_fee")
            .HasPrecision(12, 2)
            .IsRequired();

        builder.Property(tournament => tournament.Currency)
            .HasConversion(currency => currency.Value, value => Currency.FromDatabase(value))
            .HasColumnName("currency")
            .HasMaxLength(Currency.LENGTH)
            .IsRequired();

        builder.Property(tournament => tournament.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(tournament => tournament.UpdatedAt)
            .HasColumnName("updated_at")
            .IsRequired();

        builder.Property(tournament => tournament.Version)
            .IsRowVersion()
            .HasColumnName("xmin");
    }
}
