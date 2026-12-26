using Idtp.Entity.Common;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.Bookings;
using Idtp.Service.Interfaces.Repositories;
using Idtp.Service.Interfaces.Services;

namespace Idtp.Service.Services;

public sealed class EnquiryService(
    IEnquiryRepository enquiryRepository,
    IHotelRepository hotelRepository,
    ITourRepository tourRepository,
    IGuideRepository guideRepository,
    IDiningRepository diningRepository,
    IWellnessRepository wellnessRepository,
    INightlifeRepository nightlifeRepository,
    IGroundTransportRepository groundTransportRepository,
    IRetailRepository retailRepository,
    IEventOrganizerRepository eventOrganizerRepository,
    IOrganizationRepository organizationRepository,
    INotificationRepository notificationRepository,
    IOrganizationAccessGuard accessGuard,
    IUnitOfWork unitOfWork,
    IClock clock) : IEnquiryService
{
    public async Task<Result<TravelerEnquiryDto>> CreateEnquiryAsync(
        Guid travelerUserId,
        CreateEnquiryRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!Enum.TryParse<StakeholderCategory>(request.Category, ignoreCase: true, out var category))
        {
            return Result<TravelerEnquiryDto>.Failure(
                AppError.Validation("invalid_category", "Unknown stakeholder category."));
        }

        if (string.IsNullOrWhiteSpace(request.Subject) || string.IsNullOrWhiteSpace(request.Message))
        {
            return Result<TravelerEnquiryDto>.Failure(
                AppError.Validation("missing_subject_or_message", "Both subject and message are required."));
        }

        if (!ContactNormalizer.TryNormalizePhone(request.ContactPhone, out var phone))
        {
            return Result<TravelerEnquiryDto>.Failure(
                AppError.Validation("invalid_phone", "A valid contact_phone is required."));
        }

        string? email = null;
        if (!string.IsNullOrWhiteSpace(request.ContactEmail))
        {
            if (!ContactNormalizer.TryNormalizeEmail(request.ContactEmail, out var normalizedEmail))
            {
                return Result<TravelerEnquiryDto>.Failure(
                    AppError.Validation("invalid_email", "Invalid contact_email."));
            }
            email = normalizedEmail;
        }

        var orgId = await ResolvePublishedTargetOrganizationAsync(category, request.TargetId, cancellationToken);
        if (!orgId.HasValue)
        {
            return Result<TravelerEnquiryDto>.Failure(
                AppError.NotFound("target_not_found", "Published listing target was not found."));
        }

        var now = clock.UtcNow;
        var enquiry = new Enquiry
        {
            Id = Guid.NewGuid(),
            TravelerUserId = travelerUserId,
            OrganizationId = orgId.Value,
            Category = category,
            TargetId = request.TargetId,
            Status = EnquiryStatus.Open,
            Subject = request.Subject.Trim(),
            Message = request.Message.Trim(),
            ContactEmail = email,
            ContactPhone = phone,
            CreatedAt = now
        };

        enquiryRepository.Add(enquiry);

        var members = await organizationRepository.ListMembersAsync(orgId.Value, cancellationToken);
        var recipientIds = members
            .Where(m => m.Status == OrganizationMemberStatus.Active && m.UserId.HasValue)
            .Select(m => m.UserId!.Value)
            .Distinct()
            .ToArray();

        if (recipientIds.Length > 0)
        {
            notificationRepository.AddRange(recipientIds.Select(uid => new Notification
            {
                Id = Guid.NewGuid(),
                RecipientUserId = uid,
                OrganizationId = orgId.Value,
                Type = NotificationType.EnquiryReceived,
                TitleEn = $"New enquiry: {enquiry.Subject}",
                TitleMy = $"စုံစမ်းမေးမြန်းမှုအသစ် - {enquiry.Subject}",
                BodyEn = "A traveler sent a new enquiry to your listing.",
                BodyMy = "ခရီးသွားတစ်ဦးမှ သင့်လုပ်ငန်းသို့ စုံစမ်းမေးမြန်းမှုအသစ် ပေးပို့ထားပါသည်။",
                ReferenceType = "Enquiry",
                ReferenceId = enquiry.Id,
                CreatedAt = now
            }));
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<TravelerEnquiryDto>.Success(ToTravelerDto(enquiry));
    }

    public async Task<Result<PagedResponse<TravelerEnquiryDto>>> ListMyEnquiriesAsync(
        Guid travelerUserId,
        string? status,
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        EnquiryStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<EnquiryStatus>(status, true, out var st))
            {
                return Result<PagedResponse<TravelerEnquiryDto>>.Failure(
                    AppError.Validation("invalid_status", "Status must be Open, Answered, or Closed."));
            }
            parsedStatus = st;
        }

        var (items, totalCount) = await enquiryRepository.ListByTravelerAsync(
            travelerUserId,
            parsedStatus,
            pagination.Offset,
            pagination.PageSize,
            cancellationToken);

        return Result<PagedResponse<TravelerEnquiryDto>>.Success(
            new PagedResponse<TravelerEnquiryDto>(items.Select(ToTravelerDto).ToArray(), totalCount, pagination.Page, pagination.PageSize));
    }

    public async Task<Result<TravelerEnquiryDto>> GetMyEnquiryAsync(
        Guid travelerUserId,
        Guid enquiryId,
        CancellationToken cancellationToken = default)
    {
        var enquiry = await enquiryRepository.GetByIdAsync(enquiryId, cancellationToken);
        if (enquiry is null || enquiry.TravelerUserId != travelerUserId)
        {
            return Result<TravelerEnquiryDto>.Failure(
                AppError.NotFound("enquiry_not_found", "Enquiry was not found."));
        }

        return Result<TravelerEnquiryDto>.Success(ToTravelerDto(enquiry));
    }

    public async Task<Result<PagedResponse<ProviderEnquiryDto>>> ListProviderEnquiriesAsync(
        Guid actorUserId,
        Guid organizationId,
        string? status,
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        var access = await accessGuard.AuthorizeAsync(actorUserId, organizationId, cancellationToken: cancellationToken);
        if (access.IsFailure)
        {
            return Result<PagedResponse<ProviderEnquiryDto>>.Failure(access.Error!.Value);
        }

        EnquiryStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<EnquiryStatus>(status, true, out var st))
            {
                return Result<PagedResponse<ProviderEnquiryDto>>.Failure(
                    AppError.Validation("invalid_status", "Status must be Open, Answered, or Closed."));
            }
            parsedStatus = st;
        }

        var (items, totalCount) = await enquiryRepository.ListByOrganizationAsync(
            organizationId,
            parsedStatus,
            pagination.Offset,
            pagination.PageSize,
            cancellationToken);

        return Result<PagedResponse<ProviderEnquiryDto>>.Success(
            new PagedResponse<ProviderEnquiryDto>(items.Select(ToProviderDto).ToArray(), totalCount, pagination.Page, pagination.PageSize));
    }

    public async Task<Result<ProviderEnquiryDto>> ReplyEnquiryAsync(
        Guid actorUserId,
        Guid organizationId,
        Guid enquiryId,
        ReplyEnquiryRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var access = await accessGuard.AuthorizeAsync(
            actorUserId,
            organizationId,
            requiredPermission: OrganizationPermissions.BookingReview,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<ProviderEnquiryDto>.Failure(access.Error!.Value);
        }

        if (string.IsNullOrWhiteSpace(request.ReplyMessage))
        {
            return Result<ProviderEnquiryDto>.Failure(
                AppError.Validation("missing_reply", "reply_message is required."));
        }

        var enquiry = await enquiryRepository.GetByIdAsync(enquiryId, cancellationToken);
        if (enquiry is null || enquiry.OrganizationId != organizationId)
        {
            return Result<ProviderEnquiryDto>.Failure(
                AppError.NotFound("enquiry_not_found", "Enquiry was not found."));
        }

        if (ConcurrencyGuard.Check(enquiry, request.ExpectedVersion) is { } conflict)
        {
            return Result<ProviderEnquiryDto>.Failure(conflict);
        }

        var now = clock.UtcNow;
        enquiry.ReplyMessage = request.ReplyMessage.Trim();
        enquiry.PrivateOperatorNote = CatalogWorkflow.TrimOrNull(request.PrivateOperatorNote);
        enquiry.RepliedByUserId = actorUserId;
        enquiry.RepliedAt = now;
        enquiry.Status = EnquiryStatus.Answered;

        enquiryRepository.Update(enquiry);

        notificationRepository.Add(new Notification
        {
            Id = Guid.NewGuid(),
            RecipientUserId = enquiry.TravelerUserId,
            OrganizationId = organizationId,
            Type = NotificationType.EnquiryAnswered,
            TitleEn = $"Reply to your enquiry: {enquiry.Subject}",
            TitleMy = $"သင်၏ စုံစမ်းမေးမြန်းမှုအတွက် ပြန်ကြားချက် - {enquiry.Subject}",
            BodyEn = "The provider has replied to your enquiry.",
            BodyMy = "လုပ်ငန်းဘက်မှ သင်၏ စုံစမ်းမေးမြန်းမှုကို ပြန်လည်ဖြေကြားထားပါသည်။",
            ReferenceType = "Enquiry",
            ReferenceId = enquiry.Id,
            CreatedAt = now
        });

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<ProviderEnquiryDto>.Success(ToProviderDto(enquiry));
    }

    private async Task<Guid?> ResolvePublishedTargetOrganizationAsync(
        StakeholderCategory category,
        Guid targetId,
        CancellationToken ct) =>
        category switch
        {
            StakeholderCategory.Accommodation => (await hotelRepository.GetPropertyByIdAsync(targetId, false, ct)) is { Status: ListingStatus.Published } h ? h.OrganizationId : null,
            StakeholderCategory.TourOperator => (await tourRepository.GetPackageByIdAsync(targetId, ct)) is { Status: ListingStatus.Published } p
                ? p.OrganizationId
                : (await tourRepository.GetOperatorProfileByIdAsync(targetId, ct)) is { Status: ListingStatus.Published } op
                    ? op.OrganizationId
                    : null,
            StakeholderCategory.TourGuide => (await guideRepository.GetByIdAsync(targetId, ct)) is { Status: ListingStatus.Published } g ? g.OrganizationId : null,
            StakeholderCategory.Dining => (await diningRepository.GetByIdAsync(targetId, ct)) is { Status: ListingStatus.Published } d ? d.OrganizationId : null,
            StakeholderCategory.Wellness => (await wellnessRepository.GetByIdAsync(targetId, ct)) is { Status: ListingStatus.Published } w ? w.OrganizationId : null,
            StakeholderCategory.Nightlife => (await nightlifeRepository.GetByIdAsync(targetId, ct)) is { Status: ListingStatus.Published } n ? n.OrganizationId : null,
            StakeholderCategory.GroundTransport => (await groundTransportRepository.GetByIdAsync(targetId, ct)) is { Status: ListingStatus.Published } gt ? gt.OrganizationId : null,
            StakeholderCategory.Retail => (await retailRepository.GetByIdAsync(targetId, ct)) is { Status: ListingStatus.Published } r ? r.OrganizationId : null,
            StakeholderCategory.EventOrganizer => (await eventOrganizerRepository.GetByIdAsync(targetId, ct)) is { Status: ListingStatus.Published } ev ? ev.OrganizationId : null,
            _ => null
        };

    private static TravelerEnquiryDto ToTravelerDto(Enquiry e) =>
        new(e.Id, e.OrganizationId, e.Category.ToString(), e.TargetId, e.Status.ToString(),
            e.Subject, e.Message, e.ContactEmail, e.ContactPhone, e.ReplyMessage, e.RepliedAt, e.Version, e.CreatedAt);

    private static ProviderEnquiryDto ToProviderDto(Enquiry e) =>
        new(e.Id, e.TravelerUserId, e.OrganizationId, e.Category.ToString(), e.TargetId, e.Status.ToString(),
            e.Subject, e.Message, e.ContactEmail, e.ContactPhone, e.ReplyMessage, e.PrivateOperatorNote,
            e.RepliedByUserId, e.RepliedAt, e.Version, e.CreatedAt);
}
