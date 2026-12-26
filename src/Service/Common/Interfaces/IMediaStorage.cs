namespace Idtp.Service.Common.Interfaces;

public sealed record StoredMediaResult(
    string StoragePath,
    string Sha256Hash,
    long SizeBytes);

public interface IMediaStorage
{
    Task<StoredMediaResult> SaveAsync(
        Stream content,
        string originalFileName,
        string contentType,
        CancellationToken cancellationToken = default);

    Task<Stream?> OpenReadAsync(
        string storagePath,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        string storagePath,
        CancellationToken cancellationToken = default);
}
