namespace MediaFiles.Application.FilesStorage;

public interface IChunkSizeCalculator
{
    Result<(int ChunkSize, int TotalChunks), Error> Calculate(
        long fileSize);
}