using System.Diagnostics;
using System.Globalization;
using Idtp.Entity.Common;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos;
using Idtp.Service.Dtos.Reports;
using Idtp.Service.Interfaces.Repositories;
using Idtp.Service.Interfaces.Services;

namespace Idtp.Service.Services;

public sealed class AuditService(
    IAuditRepository auditRepository,
    IClock clock) : IAuditService
{
    private const int MaxExportRows = 5000;

    public void Record(
        Guid? actorUserId,
        string action,
        string entityType,
        string entityId,
        string outcome = "Succeeded",
        object? details = null,
        string? actorEmail = null,
        string? ipAddress = null,
        string? traceId = null)
    {
        var resolvedTraceId = traceId ?? Activity.Current?.TraceId.ToHexString();
        auditRepository.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            ActorUserId = actorUserId == Guid.Empty ? null : actorUserId,
            ActorEmail = actorEmail,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Outcome = outcome,
            DetailsJson = details is null ? null : CatalogMappings.SerializeJson(details),
            IpAddress = ipAddress,
            TraceId = resolvedTraceId,
            CreatedAt = clock.UtcNow
        });
    }

    public async Task<Result<PagedResponse<AuditLogDto>>> ListAsync(
        Guid? actorUserId,
        string? action,
        string? entityType,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        var (items, totalCount) = await auditRepository.ListAsync(
            actorUserId,
            action?.Trim(),
            entityType?.Trim(),
            fromUtc,
            toUtc,
            pagination.Offset,
            pagination.PageSize,
            cancellationToken);

        return Result<PagedResponse<AuditLogDto>>.Success(
            new PagedResponse<AuditLogDto>(items.Select(ToDto).ToArray(), totalCount, pagination.Page, pagination.PageSize));
    }

    public async Task<Result<AuditLogDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var log = await auditRepository.GetByIdAsync(id, cancellationToken);
        return log is null
            ? Result<AuditLogDto>.Failure(AppError.NotFound("audit_log_not_found", "Audit log entry was not found."))
            : Result<AuditLogDto>.Success(ToDto(log));
    }

    public async Task<Result<CsvExportFile>> ExportCsvAsync(
        Guid? actorUserId,
        string? action,
        string? entityType,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken = default)
    {
        if (toUtc < fromUtc || (toUtc - fromUtc).TotalDays > 93)
        {
            return Result<CsvExportFile>.Failure(
                AppError.Validation("invalid_export_window", "Export window must be valid and at most 93 days."));
        }

        var rows = await auditRepository.ListForExportAsync(
            actorUserId,
            action?.Trim(),
            entityType?.Trim(),
            fromUtc,
            toUtc,
            MaxExportRows,
            cancellationToken);

        var headers = new[]
        {
            "id", "occurred_at_utc", "actor_user_id", "actor_email",
            "action", "entity_type", "entity_id", "outcome", "ip_address", "trace_id"
        };

        var csvBytes = CsvBuilder.Build(
            headers,
            rows.Select(r => (IReadOnlyList<string?>)
            [
                r.Id.ToString("D"),
                r.CreatedAt.ToString("O", CultureInfo.InvariantCulture),
                r.ActorUserId?.ToString("D"),
                r.ActorEmail,
                r.Action,
                r.EntityType,
                r.EntityId,
                r.Outcome,
                r.IpAddress,
                r.TraceId
            ]));

        var fileName = string.Create(CultureInfo.InvariantCulture, $"audit-export-{clock.UtcNow:yyyyMMdd-HHmmss}.csv");
        return Result<CsvExportFile>.Success(new CsvExportFile(csvBytes, fileName));
    }

    private static AuditLogDto ToDto(AuditLog log) =>
        new(
            log.Id,
            log.ActorUserId,
            log.ActorEmail,
            log.Action,
            log.EntityType,
            log.EntityId,
            log.Outcome,
            log.DetailsJson,
            log.IpAddress,
            log.TraceId,
            log.CreatedAt);
}

public sealed class AdminReportService(
    IReportRepository reportRepository,
    IClock clock) : IAdminReportService
{
    private const int MaxExportRows = 10000;

    public async Task<Result<DashboardOverviewDto>> GetOverviewAsync(
        CancellationToken cancellationToken = default)
    {
        var overview = await reportRepository.GetDashboardOverviewAsync(clock.UtcNow, cancellationToken);
        return Result<DashboardOverviewDto>.Success(overview);
    }

    public async Task<Result<CsvExportFile>> ExportCatalogCsvAsync(
        string? listingKind,
        Guid? regionId,
        string? status,
        CancellationToken cancellationToken = default)
    {
        ListingStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<ListingStatus>(status, true, out var st))
            {
                return Result<CsvExportFile>.Failure(
                    AppError.Validation("invalid_status", "Unknown listing status."));
            }
            parsedStatus = st;
        }

        var rows = await reportRepository.GetCatalogExportRowsAsync(
            listingKind?.Trim(),
            regionId,
            parsedStatus,
            MaxExportRows,
            cancellationToken);

        var headers = new[]
        {
            "listing_kind", "listing_id", "organization_id", "region_code",
            "name_en", "name_my", "status", "is_featured", "published_at_utc", "created_at_utc"
        };

        var csvBytes = CsvBuilder.Build(
            headers,
            rows.Select(r => (IReadOnlyList<string?>)
            [
                r.ListingKind,
                r.ListingId.ToString("D"),
                r.OrganizationId.ToString("D"),
                r.RegionCode,
                r.NameEn,
                r.NameMy,
                r.Status,
                r.IsFeatured ? "true" : "false",
                r.PublishedAt?.ToString("O", CultureInfo.InvariantCulture),
                r.CreatedAt.ToString("O", CultureInfo.InvariantCulture)
            ]));

        var fileName = string.Create(CultureInfo.InvariantCulture, $"catalog-export-{clock.UtcNow:yyyyMMdd-HHmmss}.csv");
        return Result<CsvExportFile>.Success(new CsvExportFile(csvBytes, fileName));
    }

    public async Task<Result<CsvExportFile>> ExportBookingsCsvAsync(
        string? serviceKind,
        string? status,
        Guid? regionId,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken = default)
    {
        if (toUtc < fromUtc || (toUtc - fromUtc).TotalDays > 366)
        {
            return Result<CsvExportFile>.Failure(
                AppError.Validation("invalid_export_window", "Booking export window must be valid and at most 366 days."));
        }

        BookingServiceKind? parsedKind = null;
        if (!string.IsNullOrWhiteSpace(serviceKind))
        {
            if (!Enum.TryParse<BookingServiceKind>(serviceKind, true, out var sk))
            {
                return Result<CsvExportFile>.Failure(
                    AppError.Validation("invalid_service_kind", "Unknown booking service_kind."));
            }
            parsedKind = sk;
        }

        BookingStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<BookingStatus>(status, true, out var st))
            {
                return Result<CsvExportFile>.Failure(
                    AppError.Validation("invalid_booking_status", "Unknown booking status."));
            }
            parsedStatus = st;
        }

        var rows = await reportRepository.GetBookingExportRowsAsync(
            parsedKind,
            parsedStatus,
            regionId,
            fromUtc,
            toUtc,
            MaxExportRows,
            cancellationToken);

        var headers = new[]
        {
            "booking_code", "booking_id", "organization_id", "region_code", "service_kind",
            "status", "start_date", "end_date", "units_or_pax", "total_amount", "currency",
            "created_at_utc", "decided_at_utc"
        };

        var csvBytes = CsvBuilder.Build(
            headers,
            rows.Select(r => (IReadOnlyList<string?>)
            [
                r.BookingCode,
                r.BookingId.ToString("D"),
                r.OrganizationId.ToString("D"),
                r.RegionCode,
                r.ServiceKind,
                r.Status,
                r.StartDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                r.EndDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                r.UnitsOrPax.ToString(CultureInfo.InvariantCulture),
                r.TotalAmount.ToString("0.00", CultureInfo.InvariantCulture),
                r.Currency,
                r.CreatedAt.ToString("O", CultureInfo.InvariantCulture),
                r.DecidedAt?.ToString("O", CultureInfo.InvariantCulture)
            ]));

        var fileName = string.Create(CultureInfo.InvariantCulture, $"bookings-export-{clock.UtcNow:yyyyMMdd-HHmmss}.csv");
        return Result<CsvExportFile>.Success(new CsvExportFile(csvBytes, fileName));
    }

    public async Task<Result<PagedResponse<AdminBookingReportItemDto>>> ListBookingsReportAsync(
        string? serviceKind,
        string? status,
        Guid? regionId,
        Guid? organizationId,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        BookingServiceKind? parsedKind = null;
        if (!string.IsNullOrWhiteSpace(serviceKind))
        {
            if (!Enum.TryParse<BookingServiceKind>(serviceKind, true, out var sk))
            {
                return Result<PagedResponse<AdminBookingReportItemDto>>.Failure(
                    AppError.Validation("invalid_service_kind", "Unknown booking service_kind."));
            }
            parsedKind = sk;
        }

        BookingStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<BookingStatus>(status, true, out var st))
            {
                return Result<PagedResponse<AdminBookingReportItemDto>>.Failure(
                    AppError.Validation("invalid_booking_status", "Unknown booking status."));
            }
            parsedStatus = st;
        }

        var (items, totalCount) = await reportRepository.ListAdminBookingsReportAsync(
            parsedKind,
            parsedStatus,
            regionId,
            organizationId,
            fromUtc,
            toUtc,
            clock.UtcNow,
            pagination.Offset,
            pagination.PageSize,
            cancellationToken);

        return Result<PagedResponse<AdminBookingReportItemDto>>.Success(
            new PagedResponse<AdminBookingReportItemDto>(items, totalCount, pagination.Page, pagination.PageSize));
    }

    public async Task<Result<PagedResponse<AdminOrganizationReportItemDto>>> ListOrganizationsReportAsync(
        string? category,
        string? status,
        Guid? regionId,
        string? search,
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        StakeholderCategory? parsedCategory = null;
        if (!string.IsNullOrWhiteSpace(category))
        {
            if (!Enum.TryParse<StakeholderCategory>(category, true, out var cat))
            {
                return Result<PagedResponse<AdminOrganizationReportItemDto>>.Failure(
                    AppError.Validation("invalid_category", "Unknown stakeholder category."));
            }
            parsedCategory = cat;
        }

        OrganizationStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<OrganizationStatus>(status, true, out var st))
            {
                return Result<PagedResponse<AdminOrganizationReportItemDto>>.Failure(
                    AppError.Validation("invalid_status", "Unknown organization status."));
            }
            parsedStatus = st;
        }

        var (items, totalCount) = await reportRepository.ListAdminOrganizationsReportAsync(
            parsedCategory,
            parsedStatus,
            regionId,
            search?.Trim(),
            pagination.Offset,
            pagination.PageSize,
            cancellationToken);

        return Result<PagedResponse<AdminOrganizationReportItemDto>>.Success(
            new PagedResponse<AdminOrganizationReportItemDto>(items, totalCount, pagination.Page, pagination.PageSize));
    }

    public async Task<Result<IReadOnlyList<CatalogExportRowDto>>> ListOrganizationListingsAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var items = await reportRepository.ListOrganizationListingsAsync(organizationId, cancellationToken);
        return Result<IReadOnlyList<CatalogExportRowDto>>.Success(items);
    }
}
