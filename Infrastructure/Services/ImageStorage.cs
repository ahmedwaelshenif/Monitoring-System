using Application.Interfaces.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Infrastructure.Services;

/// <summary>
/// Stores face and ID JPEGs in separate folders under a dedicated root and
/// returns paths relative to that root for persistence in the database.
/// </summary>
public sealed class ImageStorage : IImageStorage
{
    private const int MaxImageBytes = 5 * 1024 * 1024;
    private readonly string _rootPath;

    public ImageStorage(IConfiguration configuration, IHostEnvironment environment)
    {
        var configuredRoot = configuration["ImageStorage:RootPath"];
        var root = string.IsNullOrWhiteSpace(configuredRoot)
            ? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MonitoringSystem",
                "Images")
            : Path.IsPathRooted(configuredRoot)
                ? configuredRoot
                : Path.Combine(environment.ContentRootPath, configuredRoot);

        _rootPath = Path.GetFullPath(root);
    }

    public async Task<string> SaveJpegAsync(
        Stream image,
        ImageCategory category,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (!image.CanRead)
            throw new ArgumentException("The image stream must be readable.", nameof(image));

        var folder = category switch
        {
            ImageCategory.Face => "faces",
            ImageCategory.Id => "ids",
            _ => throw new ArgumentOutOfRangeException(nameof(category), category, "Unknown image category.")
        };

        var relativePath = $"{folder}/{Guid.NewGuid():N}.jpg";
        var destinationPath = ResolvePath(relativePath);
        var directory = Path.GetDirectoryName(destinationPath)!;
        Directory.CreateDirectory(directory);

        var temporaryPath = destinationPath + ".uploading";
        try
        {
            await using (var output = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                useAsync: true))
            {
                var signature = new byte[3];
                var signatureLength = 0;
                while (signatureLength < signature.Length)
                {
                    var read = await image.ReadAsync(
                        signature.AsMemory(signatureLength), cancellationToken);
                    if (read == 0)
                        break;

                    signatureLength += read;
                }

                if (signatureLength != 3 ||
                    signature[0] != 0xFF ||
                    signature[1] != 0xD8 ||
                    signature[2] != 0xFF)
                {
                    throw new ArgumentException("The uploaded file is not a JPEG image.", nameof(image));
                }

                await output.WriteAsync(signature, cancellationToken);
                var totalBytes = signature.Length;
                var buffer = new byte[81920];
                int bytesRead;
                while ((bytesRead = await image.ReadAsync(buffer, cancellationToken)) > 0)
                {
                    totalBytes += bytesRead;
                    if (totalBytes > MaxImageBytes)
                        throw new ArgumentException("The image must be 5 MB or smaller.", nameof(image));

                    await output.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
                }
            }

            File.Move(temporaryPath, destinationPath);
            return relativePath;
        }
        catch
        {
            try
            {
                if (File.Exists(temporaryPath))
                    File.Delete(temporaryPath);
            }
            catch
            {
                // Preserve the original storage/validation exception.
            }

            throw;
        }
    }

    public Task<Stream> OpenReadAsync(
        string relativePath,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var fullPath = ResolvePath(relativePath);
        Stream stream = new FileStream(
            fullPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 81920,
            useAsync: true);
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(
        string relativePath,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var fullPath = ResolvePath(relativePath);
        if (File.Exists(fullPath))
            File.Delete(fullPath);

        return Task.CompletedTask;
    }

    public async Task<string?> ReadAsBase64Async(
        string? relativePath,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
            return null;

        await using var imageStream = await OpenReadAsync(relativePath, cancellationToken);
        using var memoryStream = new MemoryStream();
        await imageStream.CopyToAsync(memoryStream, cancellationToken);
        return Convert.ToBase64String(memoryStream.ToArray());
    }

    private string ResolvePath(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath) || Path.IsPathRooted(relativePath))
            throw new ArgumentException("An image path must be a non-empty relative path.", nameof(relativePath));

        var platformPath = relativePath
            .Replace('/', Path.DirectorySeparatorChar)
            .Replace('\\', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(_rootPath, platformPath));
        var relativeToRoot = Path.GetRelativePath(_rootPath, fullPath);

        if (relativeToRoot == ".." ||
            relativeToRoot.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) ||
            Path.IsPathRooted(relativeToRoot))
        {
            throw new ArgumentException("The image path is outside the storage directory.", nameof(relativePath));
        }

        return fullPath;
    }
}
