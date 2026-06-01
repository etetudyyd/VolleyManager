namespace MediaFiles.Application;

public interface IReadDbContext
{
    IQueryable<MediaAsset> MediaAssetsRead { get; }

}