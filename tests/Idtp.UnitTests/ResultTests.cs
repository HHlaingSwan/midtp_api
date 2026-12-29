using Idtp.Entity.Common;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Entity.ValueObjects;
using Idtp.Service.Interfaces.Repositories;
using Idtp.Service.Services;
using Xunit;

namespace Idtp.UnitTests;

public sealed class CoreArchitectureAndDomainTests
{
    [Fact]
    public void Result_SuccessAndMap_TransformValueCleanly()
    {
        var result = Result<int>.Success(21).Map(x => x * 2);

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void Money_SameCurrency_AddsCorrectly_AndRejectsCurrencyMismatch()
    {
        var m1 = new Money(100m, "usd");
        var m2 = new Money(50m, "USD");

        var total = m1.Add(m2);
        Assert.Equal(150m, total.Amount);
        Assert.Equal("USD", total.Currency);

        var mmk = new Money(1000m, "MMK");
        Assert.Throws<InvalidOperationException>(() => total.Add(mmk));
    }

    [Theory]
    [InlineData("en", true)]
    [InlineData("MY", true)]
    [InlineData("fr", false)]
    public void LocaleCode_TryParse_ValidatesSupportedLocales(string raw, bool expected)
    {
        var ok = LocaleCode.TryParse(raw, out _);
        Assert.Equal(expected, ok);
    }

    [Fact]
    public void TokenHelper_GenerateAndVerifyHash_SucceedsOnlyForExactToken()
    {
        var token = TokenHelper.GenerateSecureToken();
        var hash = TokenHelper.HashToken(token);

        Assert.True(TokenHelper.VerifyTokenHash(token, hash));
        Assert.False(TokenHelper.VerifyTokenHash(token + "x", hash));
    }

    [Fact]
    public async Task OrganizationAccessGuard_EnforcesStrictCategoryIsolation()
    {
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var hotelOrg = new Organization
        {
            Id = orgId,
            Category = StakeholderCategory.Accommodation,
            Status = OrganizationStatus.Verified,
            LegalNameEn = "Golden Yangon Hotel",
            LegalNameMy = "ရွှေရန်ကုန်ဟိုတယ်"
        };

        var member = new OrganizationMember
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            Organization = hotelOrg,
            UserId = userId,
            Role = OrganizationMemberRole.Owner,
            Status = OrganizationMemberStatus.Active
        };

        var fakeRepo = new FakeOrganizationRepository(member);
        var guard = new OrganizationAccessGuard(fakeRepo);

        var allowedHotel = await guard.AuthorizeAsync(
            userId,
            orgId,
            StakeholderCategory.Accommodation,
            OrganizationPermissions.CatalogEdit);

        Assert.True(allowedHotel.IsSuccess);

        var blockedTour = await guard.AuthorizeAsync(
            userId,
            orgId,
            StakeholderCategory.TourOperator,
            OrganizationPermissions.CatalogEdit);

        Assert.True(blockedTour.IsFailure);
        Assert.Equal(ErrorType.Forbidden, blockedTour.Error!.Value.Type);
        Assert.Equal("category_mismatch", blockedTour.Error.Value.Code);
    }

    [Fact]
    public void CatalogWorkflow_EnforcesDraftToPendingToPublishedTransitions()
    {
        var hotel = new Property
        {
            Id = Guid.NewGuid(),
            OrganizationId = Guid.NewGuid(),
            NameEn = "Bagan Sunset Resort",
            NameMy = "ပုဂံနေဝင်ဆည်းဆာဟိုတယ်",
            Status = ListingStatus.Draft
        };

        var now = DateTimeOffset.UtcNow;
        Assert.True(CatalogWorkflow.SubmitForReview(hotel, now).IsSuccess);
        Assert.Equal(ListingStatus.PendingReview, hotel.Status);

        Assert.True(CatalogWorkflow.ApplyAdminDecision(hotel, ListingStatus.Published, "Verified", now).IsSuccess);
        Assert.Equal(ListingStatus.Published, hotel.Status);
    }

    [Fact]
    public void CsvBuilder_NeutralizesSpreadsheetFormulaInjection()
    {
        Assert.Equal("'=CMD()", CsvBuilder.EscapeCell("=CMD()"));
        Assert.Equal("\"hello, \"\"world\"\"\"", CsvBuilder.EscapeCell("hello, \"world\""));
    }

    [Fact]
    public void ConcurrencyGuard_AllowsOmittedOrMatchingVersion_AndRejectsStaleVersion()
    {
        var org = new Organization
        {
            Id = Guid.NewGuid(),
            Category = StakeholderCategory.Accommodation,
            Status = OrganizationStatus.Verified,
            LegalNameEn = "Inle Lake Lodge",
            LegalNameMy = "အင်းလေးဟိုတယ်",
            Version = 42u
        };

        Assert.Null(ConcurrencyGuard.Check(org, expectedVersion: null));
        Assert.Null(ConcurrencyGuard.Check(org, expectedVersion: 42u));
        Assert.Equal(42u, org.Version);

        var conflict = ConcurrencyGuard.Check(org, expectedVersion: 41u);
        Assert.NotNull(conflict);
        Assert.Equal(ErrorType.Conflict, conflict.Value.Type);
        Assert.Equal("concurrency_conflict", conflict.Value.Code);
    }

    private sealed class FakeOrganizationRepository(OrganizationMember activeMember) : IOrganizationRepository
    {
        public Task<Organization?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(activeMember.Organization?.Id == id ? activeMember.Organization : null);

        public Task<OrganizationMember?> GetActiveMemberWithOrganizationAsync(Guid organizationId, Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(activeMember.OrganizationId == organizationId && activeMember.UserId == userId ? activeMember : null);

        public Task<IReadOnlyList<OrganizationMember>> ListActiveMembershipsForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OrganizationMember>>(activeMember.UserId == userId ? [activeMember] : []);

        public Task<IReadOnlyList<OrganizationMember>> ListMembersAsync(Guid organizationId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OrganizationMember>>([activeMember]);

        public Task<OrganizationMember?> GetMemberByIdAsync(Guid organizationId, Guid memberId, CancellationToken cancellationToken = default) =>
            Task.FromResult<OrganizationMember?>(null);

        public Task<bool> ActiveOrPendingMemberExistsAsync(Guid organizationId, Guid? userId, string? normalizedEmail, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);

        public Task<IReadOnlyList<OrganizationMember>> ListPendingInvitationsForEmailAsync(string normalizedEmail, DateTimeOffset now, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OrganizationMember>>([]);

        public Task<OrganizationMember?> GetPendingInvitationByTokenHashAsync(string tokenHash, DateTimeOffset now, CancellationToken cancellationToken = default) =>
            Task.FromResult<OrganizationMember?>(null);

        public Task<bool> HasAnyCatalogListingsAsync(Guid organizationId, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);

        public Task<(IReadOnlyList<Idtp.Service.Dtos.Organizations.OrganizationSummaryDto> Items, int TotalCount)> ListAdminSummariesAsync(StakeholderCategory? category, OrganizationStatus? status, Guid? regionId, string? search, int offset, int limit, CancellationToken cancellationToken = default) =>
            Task.FromResult<(IReadOnlyList<Idtp.Service.Dtos.Organizations.OrganizationSummaryDto>, int)>(([], 0));

        public void Add(Organization organization) { }
        public void AddRange(IEnumerable<Organization> organizations) { }
        public void Update(Organization organization) { }
        public void AddMember(OrganizationMember member) { }
        public void AddMembersRange(IEnumerable<OrganizationMember> members) { }
        public void UpdateMember(OrganizationMember member) { }
    }
}
