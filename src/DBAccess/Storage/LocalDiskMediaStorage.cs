using System.Security.Cryptography;
using Idtp.Service.Common.Interfaces;
using Microsoft.Extensions.Options;

namespace Idtp.DBAccess.Storage;

public sealed class MediaStorageOptions
{
    public const string SectionName = "MediaStorage";

    public string RootPath { get; init; } = Path.Combine(AppContext.BaseDirectory, "uploads");
}

internal sealed class LocalDiskMediaStorage(IOptions<MediaStorageOptions> options) : IMediaStorage
{
    public async Task<StoredMediaResult> SaveAsync(
        Stream content,
        string originalFileName,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        var root = Path.GetFullPath(options.Value.RootPath);
        var dateFolder = DateTimeOffset.UtcNow.ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture);
        var safeExt = SanitizeExtension(Path.GetExtension(originalFileName), contentType);
        var relativePath = Path.Combine(dateFolder, $"{Guid.NewGuid():N}{safeExt}");
        var fullPath = Path.GetFullPath(Path.Combine(root, relativePath));

        if (!fullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Invalid media storage path.");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        using var sha256 = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        long totalBytes = 0;
        var buffer = new byte[81920];

        await using (var fileStream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
        {
            int bytesRead;
            while ((bytesRead = await content.ReadAsync(buffer.AsMemory(), cancellationToken)) > 0)
            {
                sha256.AppendData(buffer, 0, bytesRead);
                await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
                totalBytes += bytesRead;
            }
        }

        var hashHex = Convert.ToHexStringLower(sha256.GetHashAndReset());
        return new StoredMediaResult(relativePath.Replace('\\', '/'), hashHex, totalBytes);
    }

    public Task<Stream?> OpenReadAsync(
        string storagePath,
        CancellationToken cancellationToken = default)
    {
        var fullPath = ResolveSafePath(storagePath);
        if (fullPath is null || !File.Exists(fullPath))
        {
            return Task.FromResult<Stream?>(null);
        }

        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 65536, useAsync: true);
        return Task.FromResult<Stream?>(stream);
    }

    public Task DeleteAsync(
        string storagePath,
        CancellationToken cancellationToken = default)
    {
        var fullPath = ResolveSafePath(storagePath);
        if (fullPath is not null && File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }

    private string? ResolveSafePath(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return null;
        }

        var root = Path.GetFullPath(options.Value.RootPath);
        var fullPath = Path.GetFullPath(Path.Combine(root, relativePath));
        return fullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? fullPath : null;
    }

    private static string SanitizeExtension(string? ext, string contentType)
    {
        if (string.Equals(contentType, "image/jpeg", StringComparison.OrdinalIgnoreCase)) return ".jpg";
        if (string.Equals(contentType, "image/png", StringComparison.OrdinalIgnoreCase)) return ".png";
        if (string.Equals(contentType, "image/webp", StringComparison.OrdinalIgnoreCase)) return ".webp";
        if (string.Equals(contentType, "application/pdf", StringComparison.OrdinalIgnoreCase)) return ".pdf";

        if (!string.IsNullOrWhiteSpace(ext) && ext.Length <= 8 && ext.Skip(1).All(char.IsAsciiLetterOrDigit))
        {
            return ext.ToLowerInvariant();
        }

        return ".bin";
    }
}
