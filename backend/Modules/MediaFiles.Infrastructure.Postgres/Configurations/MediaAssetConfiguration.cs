using System.Text.Json;
using MediaFiles.Domain.Assets;
using MediaFiles.Domain.VOs;

namespace MediaFiles.Infrastructure.Postgres.Configurations;

public class MediaAssetConfiguration : IEntityTypeConfiguration<MediaAsset>
{
    public void Configure(EntityTypeBuilder<MediaAsset> builder)
    {
        builder.ToTable("media_assets");

        builder.HasKey(x => x.Id);

        builder.HasDiscriminator<string>("asset_type")
            .HasValue<VideoAsset>("video")
            .HasValue<PreviewAsset>("preview")
            .HasValue<AvatarAsset>("avatar");

        builder.OwnsOne(m => m.MediaData, mb =>
        {
            mb.ToJson("media_data");

            mb.OwnsOne(md => md.ContentType, cb =>
            {
                cb.Property(x => x.Category).HasConversion<string>();
                cb.Property(x => x.Value);
            });

            mb.OwnsOne(md => md.FileName, fb =>
            {
                fb.Property(x => x.Name);
                fb.Property(x => x.Extension);
            });

            mb.Property(x => x.Size);
            mb.Property(x => x.ExpectedChunksCount);
        });

        builder.Property(x => x.Id).HasColumnName("id");

        builder.Property(x => x.AssetType).HasConversion<string>().HasColumnName("asset_type");

        builder.Property(x => x.Status).HasConversion<string>().HasColumnName("status");

        builder.Property(x => x.CreatedAt).HasColumnName("created_at");
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at");

        builder.Property(x => x.RawKey)
            .HasConversion(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => JsonSerializer.Deserialize<StorageKey>(v, (JsonSerializerOptions?)null)!)
            .HasColumnName("raw_key")
            .HasColumnType("jsonb");

        builder.Property(x => x.FinalKey)
            .HasConversion(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => JsonSerializer.Deserialize<StorageKey>(v, (JsonSerializerOptions?)null)!)
            .HasColumnName("final_key")
            .HasColumnType("jsonb");

        builder.OwnsOne(x => x.Owner, ob =>
        {
            ob.Property(x => x.Context).HasColumnName("context");
            ob.Property(x => x.EntityId).HasColumnName("entity_id");
        });

        builder.HasIndex(x => new { x.Status, x.CreatedAt, });
    }
}
