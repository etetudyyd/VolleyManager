using MediaFiles.Domain.Assets;
using MediaFiles.Domain.VOs;

namespace MediaFiles.Infrastructure.Postgres;

public class MediaFilesDbContext : DbContext, IReadDbContext
{
    public MediaFilesDbContext(DbContextOptions<MediaFilesDbContext> options)
        : base(options)
    {
    }

    public DbSet<MediaAsset> MediaAssets => Set<MediaAsset>();

    public IQueryable<MediaAsset> MediaAssetsRead => MediaAssets.AsQueryable().AsNoTracking();


    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("media_files");
        modelBuilder.Ignore<StorageKey>();

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MediaFilesDbContext).Assembly);
    }
}