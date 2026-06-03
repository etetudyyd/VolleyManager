using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Players.Domain;

namespace Players.Infrastructure.Persistence;

public sealed class PlayerConfiguration : IEntityTypeConfiguration<Player>
{
    public void Configure(EntityTypeBuilder<Player> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("players");

        builder.HasKey(player => player.Id);

        builder.Property(player => player.Id)
            .ValueGeneratedNever()
            .HasColumnName("id");

        builder.Property(player => player.UserId)
            .HasColumnName("user_id");

        builder.HasIndex(player => player.UserId)
            .IsUnique()
            .HasFilter("user_id IS NOT NULL");

        builder.Property(player => player.FirstName)
            .HasColumnName("first_name")
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(player => player.LastName)
            .HasColumnName("last_name")
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(player => player.BirthDate)
            .HasColumnName("birth_date");

        builder.Property(player => player.Position)
            .HasColumnName("position")
            .HasConversion<string>()
            .HasMaxLength(64);

        builder.Property(player => player.Gender)
            .HasColumnName("gender")
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.Property(player => player.HeightCm)
            .HasColumnName("height_cm");

        builder.Property(player => player.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(player => player.UpdatedAt)
            .HasColumnName("updated_at")
            .IsRequired();
    }
}
