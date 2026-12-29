using Idtp.Entity.Common;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Dtos;
using Idtp.Service.Dtos.Catalog;
using Idtp.Service.Interfaces.Repositories;
using Idtp.Service.Interfaces.Services;

namespace Idtp.Service.Services;

public sealed class MediaService(
    IMediaRepository mediaRepository,
    IMediaStorage mediaStorage,
    IOrganizationAccessGuard accessGuard,
    IUnitOfWork unitOfWork,
    IClock clock) : IMediaService
{
    public const long MaxUploadSizeBytes = 10 * 1024 * 1024; // 10 MB

    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg",
        "image/png",
        "image/webp",
        "application/pdf"
    };

    public async Task<Result<MediaFileDto>> UploadAsync(
        ICurrentUser actor,
        Guid? organizationId,
        string category,
        Stream fileStream,
        string originalFileName,
        string contentType,
        long sizeBytes,
        string? altTextEn,
        string? altTextMy,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(fileStream);

        if (!Enum.TryParse<MediaCategory>(category, ignoreCase: true, out var parsedCategory) ||
            parsedCategory == MediaCategory.VideoLink)
        {
            return Result<MediaFileDto>.Failure(
                AppError.Validation("invalid_media_category", "Category must be Logo, Cover, Gallery, or Document."));
        }

        if (sizeBytes is <= 0 or > MaxUploadSizeBytes)
        {
            return Result<MediaFileDto>.Failure(
                AppError.Validation("invalid_file_size", "File size must be between 1 byte and 10 MB."));
        }

        if (string.IsNullOrWhiteSpace(contentType) || !AllowedContentTypes.Contains(contentType))
        {
            return Result<MediaFileDto>.Failure(
                AppError.Validation("unsupported_content_type", "Allowed upload formats are JPEG, PNG, WebP, and PDF."));
        }

        var authCheck = await EnsureCanWriteMediaAsync(actor, organizationId, cancellationToken);
        if (authCheck.IsFailure)
        {
            return Result<MediaFileDto>.Failure(authCheck.Error!.Value);
        }

        var stored = await mediaStorage.SaveAsync(fileStream, originalFileName, contentType, cancellationToken);

        var media = new MediaFile
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            UploadedByUserId = actor.UserId,
            Category = parsedCategory,
            IsExternalLink = false,
            StoragePathOrUrl = stored.StoragePath,
            OriginalFileName = originalFileName.Length > 255 ? originalFileName[..255] : originalFileName,
            ContentType = contentType.ToLowerInvariant(),
            SizeBytes = stored.SizeBytes,
            Sha256Hash = stored.Sha256Hash,
            AltTextEn = CatalogWorkflow.TrimOrNull(altTextEn),
            AltTextMy = CatalogWorkflow.TrimOrNull(altTextMy),
            CreatedAt = clock.UtcNow
        };

        mediaRepository.Add(media);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<MediaFileDto>.Success(media.ToDto());
    }

    public async Task<Result<MediaFileDto>> CreateExternalLinkAsync(
        ICurrentUser actor,
        CreateMediaLinkRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(request);

        if (!Enum.TryParse<MediaCategory>(request.Category, ignoreCase: true, out var parsedCategory))
        {
            return Result<MediaFileDto>.Failure(
                AppError.Validation("invalid_media_category", "Unknown media category."));
        }

        if (!Uri.TryCreate(request.Url, UriKind.Absolute, out var parsedUri) ||
            !string.Equals(parsedUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            return Result<MediaFileDto>.Failure(
                AppError.Validation("invalid_media_url", "External media links must use a valid HTTPS URL."));
        }

        var authCheck = await EnsureCanWriteMediaAsync(actor, request.OrganizationId, cancellationToken);
        if (authCheck.IsFailure)
        {
            return Result<MediaFileDto>.Failure(authCheck.Error!.Value);
        }

        var media = new MediaFile
        {
            Id = Guid.NewGuid(),
            OrganizationId = request.OrganizationId,
            UploadedByUserId = actor.UserId,
            Category = parsedCategory,
            IsExternalLink = true,
            StoragePathOrUrl = parsedUri.ToString(),
            ContentType = "text/uri-list",
            SizeBytes = 0,
            AltTextEn = CatalogWorkflow.TrimOrNull(request.AltTextEn),
            AltTextMy = CatalogWorkflow.TrimOrNull(request.AltTextMy),
            CreatedAt = clock.UtcNow
        };

        mediaRepository.Add(media);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<MediaFileDto>.Success(media.ToDto());
    }

    public async Task<Result<MediaFileDto>> GetMetadataAsync(
        Guid mediaId,
        CancellationToken cancellationToken = default)
    {
        var media = await mediaRepository.GetByIdAsync(mediaId, cancellationToken);
        return media is null
            ? Result<MediaFileDto>.Failure(AppError.NotFound("media_not_found", "Media file was not found."))
            : Result<MediaFileDto>.Success(media.ToDto());
    }

    public async Task<Result<MediaContentResult>> OpenContentAsync(
        Guid mediaId,
        CancellationToken cancellationToken = default)
    {
        var media = await mediaRepository.GetByIdAsync(mediaId, cancellationToken);
        if (media is null || media.IsExternalLink)
        {
            return Result<MediaContentResult>.Failure(
                AppError.NotFound("media_content_not_found", "Uploaded media content was not found."));
        }

        var stream = await mediaStorage.OpenReadAsync(media.StoragePathOrUrl, cancellationToken);
        if (stream is null)
        {
            return Result<MediaContentResult>.Failure(
                AppError.NotFound("media_file_missing", "Stored media file is unavailable."));
        }

        return Result<MediaContentResult>.Success(
            new MediaContentResult(stream, media.ContentType, media.OriginalFileName));
    }

    public async Task<Result<IReadOnlyList<MediaFileDto>>> ListOrganizationMediaAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var access = await accessGuard.AuthorizeAsync(userId, organizationId, cancellationToken: cancellationToken);
        if (access.IsFailure)
        {
            return Result<IReadOnlyList<MediaFileDto>>.Failure(access.Error!.Value);
        }

        var files = await mediaRepository.ListByOrganizationAsync(organizationId, cancellationToken);
        return Result<IReadOnlyList<MediaFileDto>>.Success(files.Select(f => f.ToDto()).ToArray());
    }

    public async Task<Result> DeleteAsync(
        ICurrentUser actor,
        Guid mediaId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var media = await mediaRepository.GetByIdAsync(mediaId, cancellationToken);
        if (media is null)
        {
            return Result.Failure(AppError.NotFound("media_not_found", "Media file was not found."));
        }

        var authCheck = await EnsureCanWriteMediaAsync(actor, media.OrganizationId, cancellationToken);
        if (authCheck.IsFailure)
        {
            return authCheck;
        }

        await using (var tx = await unitOfWork.BeginTransactionAsync(cancellationToken))
        {
            await mediaRepository.DetachReferencesAsync(mediaId, cancellationToken);
            mediaRepository.Remove(media);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
        }

        if (!media.IsExternalLink)
        {
            await mediaStorage.DeleteAsync(media.StoragePathOrUrl, cancellationToken);
        }

        return Result.Success();
    }

    private async Task<Result> EnsureCanWriteMediaAsync(
        ICurrentUser actor,
        Guid? organizationId,
        CancellationToken cancellationToken)
    {
        if (organizationId.HasValue)
        {
            var access = await accessGuard.AuthorizeAsync(
                actor.UserId,
                organizationId.Value,
                requiredPermission: OrganizationPermissions.MediaManage,
                cancellationToken: cancellationToken);

            return access.IsFailure ? Result.Failure(access.Error!.Value) : Result.Success();
        }

        if (actor.Audience == UserAudience.InternalStaff && actor.HasPermission(PlatformPermissions.CatalogReview))
        {
            return Result.Success();
        }

        return Result.Failure(
            AppError.Forbidden("media_upload_forbidden", "Organization ID or editorial staff permission is required to manage media."));
    }
}
