using Idtp.Entity.Common;
using Idtp.Entity.Enums;

namespace Idtp.Service.Services;

public static class CatalogWorkflow
{
    public static Result SubmitForReview(ICatalogListing listing, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(listing);

        if (listing.Status is not (ListingStatus.Draft or ListingStatus.ReturnedForChanges))
        {
            return Result.Failure(AppError.Conflict(
                "invalid_status_transition",
                $"Listing in status '{listing.Status}' cannot be submitted for review."));
        }

        if (string.IsNullOrWhiteSpace(listing.NameEn) || string.IsNullOrWhiteSpace(listing.NameMy))
        {
            return Result.Failure(AppError.Validation(
                "bilingual_name_required",
                "Both English (name_en) and Myanmar (name_my) names are required before submission."));
        }

        if (!listing.RegionId.HasValue || listing.RegionId.Value == Guid.Empty)
        {
            return Result.Failure(AppError.Validation(
                "region_required",
                "A State / Region (region_id) is required before submitting a listing."));
        }

        listing.Status = ListingStatus.PendingReview;
        listing.SubmittedAt = now;
        return Result.Success();
    }

    public static Result WithdrawSubmission(ICatalogListing listing)
    {
        ArgumentNullException.ThrowIfNull(listing);

        if (listing.Status != ListingStatus.PendingReview)
        {
            return Result.Failure(AppError.Conflict(
                "invalid_status_transition",
                "Only a PendingReview listing can be withdrawn back to Draft."));
        }

        listing.Status = ListingStatus.Draft;
        return Result.Success();
    }

    public static Result ApplyAdminDecision(
        ICatalogListing listing,
        ListingStatus targetStatus,
        string? reviewNote,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(listing);

        switch (targetStatus)
        {
            case ListingStatus.Published:
                if (listing.Status is not (ListingStatus.PendingReview or ListingStatus.Suspended or ListingStatus.Draft))
                {
                    return Result.Failure(AppError.Conflict(
                        "invalid_status_transition",
                        $"Cannot publish listing from status '{listing.Status}'."));
                }
                listing.Status = ListingStatus.Published;
                listing.PublishedAt = now;
                listing.ReviewNote = TrimOrNull(reviewNote);
                return Result.Success();

            case ListingStatus.ReturnedForChanges:
                if (listing.Status != ListingStatus.PendingReview)
                {
                    return Result.Failure(AppError.Conflict(
                        "invalid_status_transition",
                        "Only a PendingReview listing can be returned for changes."));
                }
                listing.Status = ListingStatus.ReturnedForChanges;
                listing.ReviewNote = TrimOrNull(reviewNote);
                return Result.Success();

            case ListingStatus.Suspended:
                if (listing.Status != ListingStatus.Published)
                {
                    return Result.Failure(AppError.Conflict(
                        "invalid_status_transition",
                        "Only a Published listing can be suspended."));
                }
                listing.Status = ListingStatus.Suspended;
                listing.ReviewNote = TrimOrNull(reviewNote);
                return Result.Success();

            case ListingStatus.Archived:
                listing.Status = ListingStatus.Archived;
                listing.IsFeatured = false;
                listing.FeaturedOrder = null;
                listing.ReviewNote = TrimOrNull(reviewNote);
                return Result.Success();

            default:
                return Result.Failure(AppError.Validation(
                    "unsupported_review_decision",
                    "Admin decision status must be Published, ReturnedForChanges, Suspended, or Archived."));
        }
    }

    public static string[] CleanStrings(IReadOnlyList<string>? values) =>
        values?
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Select(v => v.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray() ?? [];

    public static Guid[] CleanGuids(IReadOnlyList<Guid>? values) =>
        values?
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToArray() ?? [];

    public static string? TrimOrNull(string? input) =>
        string.IsNullOrWhiteSpace(input) ? null : input.Trim();
}
