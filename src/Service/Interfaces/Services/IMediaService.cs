using Idtp.Entity.Common;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Dtos.Catalog;

namespace Idtp.Service.Interfaces.Services;

public sealed record MediaContentResult(
    Stream Stream,
    string ContentType,
    string? DownloadFileName);

public interface IMediaService
{
    Task<Result<MediaFileDto>> UploadAsync(
        ICurrentUser actor,
        Guid? organizationId,
        string category,
        Stream fileStream,
        string originalFileName,
        string contentType,
        long sizeBytes,
        string? altTextEn,
        string? altTextMy,
        CancellationToken cancellationToken = default);

    Task<Result<MediaFileDto>> CreateExternalLinkAsync(
        ICurrentUser actor,
        CreateMediaLinkRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<MediaFileDto>> GetMetadataAsync(
        Guid mediaId,
        CancellationToken cancellationToken = default);

    Task<Result<MediaContentResult>> OpenContentAsync(
        Guid mediaId,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<MediaFileDto>>> ListOrganizationMediaAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default);

    Task<Result> DeleteAsync(
        ICurrentUser actor,
        Guid mediaId,
        CancellationToken cancellationToken = default);
}
