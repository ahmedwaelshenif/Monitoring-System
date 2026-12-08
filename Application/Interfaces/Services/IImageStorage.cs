namespace Application.Interfaces.Services;

public enum ImageCategory
{
    Face,
    Id
}

public interface IImageStorage
{
    Task<string> SaveJpegAsync(
        Stream image,
        ImageCategory category,
        CancellationToken cancellationToken = default);

    Task<Stream> OpenReadAsync(
        string relativePath,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        string relativePath,
        CancellationToken cancellationToken = default);

    Task<string?> ReadAsBase64Async(
        string? relativePath,
        CancellationToken cancellationToken = default);
}