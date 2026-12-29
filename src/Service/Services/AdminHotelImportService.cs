using System.Globalization;
using System.Text;
using Idtp.Entity.Common;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos;
using Idtp.Service.Dtos.Organizations;
using Idtp.Service.Interfaces.Repositories;
using Idtp.Service.Interfaces.Services;
using Idtp.Service.Utilities;

namespace Idtp.Service.Services;

public sealed class AdminHotelImportService(
    IOrganizationRepository organizationRepository,
    IHotelRepository hotelRepository,
    IUserRepository userRepository,
    IRegionRepository regionRepository,
    ICatalogOptionRepository catalogOptionRepository,
    IMediaRepository mediaRepository,
    IPasswordHasher passwordHasher,
    IAuditService auditService,
    IUnitOfWork unitOfWork,
    IClock clock) : IAdminHotelImportService
{
    public const string DefaultOwnerPassword = "password123";

    private static readonly Dictionary<string, AccommodationType> CategoryAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["hotel"] = AccommodationType.Hotel,
        ["resort"] = AccommodationType.Resort,
        ["guesthouse"] = AccommodationType.Guesthouse,
        ["guest house"] = AccommodationType.Guesthouse,
        ["bed & breakfast / guest house"] = AccommodationType.Guesthouse,
        ["bed and breakfast"] = AccommodationType.Guesthouse,
        ["b&b"] = AccommodationType.Guesthouse,
        ["hostel"] = AccommodationType.Hostel,
        ["boutique hotel"] = AccommodationType.BoutiqueHotel,
        ["boutiquehotel"] = AccommodationType.BoutiqueHotel,
        ["eco-lodge / forest lodge"] = AccommodationType.EcoLodge,
        ["eco lodge"] = AccommodationType.EcoLodge,
        ["ecolodge"] = AccommodationType.EcoLodge,
        ["forest lodge"] = AccommodationType.EcoLodge,
        ["serviced apartment"] = AccommodationType.ServicedApartment,
        ["servicedapartment"] = AccommodationType.ServicedApartment,
        ["glamping / camp site"] = AccommodationType.Glamping,
        ["glamping"] = AccommodationType.Glamping,
        ["camp site"] = AccommodationType.Glamping,
    };

    private static readonly Dictionary<string, string> HotelAmenityAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["wifi"] = "free_high_speed_wifi",
        ["wi fi"] = "free_high_speed_wifi",
        ["wi-fi"] = "free_high_speed_wifi",
        ["free wifi"] = "free_high_speed_wifi",
        ["free high speed wifi"] = "free_high_speed_wifi",
        ["free high-speed wi-fi"] = "free_high_speed_wifi",
        ["free high-speed wi-fi (wi fi)"] = "free_high_speed_wifi",
        ["business center"] = "business_center",
        ["restaurant"] = "onsite_restaurant",
        ["on-site restaurant"] = "onsite_restaurant",
        ["onsite restaurant"] = "onsite_restaurant",
        ["bar"] = "bar_lounge",
        ["lounge"] = "bar_lounge",
        ["bar / lounge"] = "bar_lounge",
        ["room service"] = "room_service_24h",
        ["24-hour room service"] = "room_service_24h",
        ["breakfast"] = "complimentary_breakfast",
        ["complimentary breakfast"] = "complimentary_breakfast",
        ["halal"] = "halal_food",
        ["halal food"] = "halal_food",
        ["halal food available"] = "halal_food",
        ["vegetarian"] = "vegetarian_vegan",
        ["vegan"] = "vegetarian_vegan",
        ["vegetarian / vegan options"] = "vegetarian_vegan",
        ["pool"] = "swimming_pool",
        ["swimming pool"] = "swimming_pool",
        ["outdoor / indoor swimming pool"] = "swimming_pool",
        ["outdoor / indoor swimming pool (pool)"] = "swimming_pool",
        ["gym"] = "fitness_gym",
        ["fitness"] = "fitness_gym",
        ["fitness center"] = "fitness_gym",
        ["fitness center / gym"] = "fitness_gym",
        ["spa"] = "spa_massage",
        ["massage"] = "spa_massage",
        ["spa & massage"] = "spa_massage",
        ["garden"] = "garden_terrace",
        ["terrace"] = "garden_terrace",
        ["garden / sun terrace"] = "garden_terrace",
        ["front desk"] = "front_desk_24h",
        ["24-hour front desk"] = "front_desk_24h",
        ["shuttle"] = "airport_shuttle",
        ["shuttle bus"] = "airport_shuttle",
        ["shutter bus"] = "airport_shuttle",
        ["airport shuttle"] = "airport_shuttle",
        ["airport transportation / shuttle"] = "airport_shuttle",
        ["parking"] = "free_parking",
        ["free parking"] = "free_parking",
        ["free on-site parking"] = "free_parking",
        ["free on-site parking (parking)"] = "free_parking",
        ["ev charging"] = "ev_charging",
        ["ev charging station"] = "ev_charging",
        ["laundry"] = "laundry_dry_cleaning",
        ["dry cleaning"] = "laundry_dry_cleaning",
        ["laundry / dry cleaning"] = "laundry_dry_cleaning",
    };

    private static readonly Dictionary<string, string> SafetyAccessibilityAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["wheelchair"] = "wheelchair_accessible",
        ["wheelchair accessible"] = "wheelchair_accessible",
        ["wheelchair accessible entrance"] = "wheelchair_accessible",
        ["wheelchair accessible room"] = "wheelchair_accessible",
        ["elevator"] = "elevator_lift",
        ["lift"] = "elevator_lift",
        ["elevator access"] = "elevator_lift",
        ["elevator / lift access"] = "elevator_lift",
        ["cctv"] = "cctv_security_24_7",
        ["cctv and security24hours"] = "cctv_security_24_7",
        ["24/7 cctv & security"] = "cctv_security_24_7",
        ["fire safety"] = "fire_safety_exit_maps",
        ["fire safety & emergency exit maps"] = "fire_safety_exit_maps",
        ["first aid"] = "first_aid_kit",
        ["first aid kit"] = "first_aid_kit",
        ["first aid kit available"] = "first_aid_kit",
    };

    private static readonly Dictionary<string, string> PaymentAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["cash"] = "cash_mmk_usd",
        ["cash (mmk / usd)"] = "cash_mmk_usd",
        ["international cards"] = "international_cards",
        ["international cards (visa / mastercard / jcb)"] = "international_cards",
        ["cards"] = "international_cards",
        ["local mobile wallet"] = "local_mobile_wallet",
        ["mobile wallet"] = "local_mobile_wallet",
        ["local mobile wallet (mmqr / kbzpay / wavepay / aya pay / cb pay)"] = "local_mobile_wallet",
    };

    private static readonly Dictionary<string, string> CancellationAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["free cancellation"] = "free_cancellation",
        ["free_cancellation"] = "free_cancellation",
        ["non-refundable"] = "non_refundable",
        ["non refundable"] = "non_refundable",
        ["non_refundable"] = "non_refundable",
        ["partially refundable"] = "partially_refundable",
        ["partially_refundable"] = "partially_refundable",
    };

    private static readonly Dictionary<string, string> InRoomAmenityAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["air conditioning"] = "air_conditioning",
        ["ac"] = "air_conditioning",
        ["free wi-fi"] = "free_wifi",
        ["free wifi"] = "free_wifi",
        ["wifi"] = "free_wifi",
        ["flat-screen tv with cable"] = "flat_screen_tv",
        ["flat screen tv"] = "flat_screen_tv",
        ["tv"] = "flat_screen_tv",
        ["mini bar / refrigerator"] = "mini_bar_fridge",
        ["mini bar"] = "mini_bar_fridge",
        ["refrigerator"] = "mini_bar_fridge",
        ["in-room safe box"] = "safe_box",
        ["safe box"] = "safe_box",
        ["private bathroom & bathtub"] = "private_bathroom_bathtub",
        ["private bathroom"] = "private_bathroom_bathtub",
        ["bathtub"] = "private_bathroom_bathtub",
        ["private balcony / terrace"] = "private_balcony",
        ["balcony"] = "private_balcony",
        ["coffee / tea maker & electric kettle"] = "coffee_tea_kettle",
        ["coffee / tea maker"] = "coffee_tea_kettle",
        ["kettle"] = "coffee_tea_kettle",
        ["emergency light"] = "emergency_light_kit",
        ["emergency light, lighter & candles"] = "emergency_light_kit",
    };

    public async Task<Result<HotelImportResultDto>> ImportHotelsFromExcelAsync(
        ICurrentUser actor,
        Stream xlsxStream,
        bool dryRun,
        bool verifyImmediately,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(xlsxStream);

        IReadOnlyList<XlsxSheetData> sheets;
        try
        {
            sheets = XlsxWorkbookReader.ReadWorkbook(xlsxStream);
        }
        catch (Exception)
        {
            return Result<HotelImportResultDto>.Failure(
                AppError.Validation("invalid_excel_file", "Unable to read the uploaded .xlsx workbook. Please upload a valid Excel (.xlsx) file."));
        }

        var hotelSheet = sheets.FirstOrDefault(s =>
            !IsDictionaryOrEnumSheet(s) &&
            (s.NormalizedHeaders.Contains("hotel_name_en") || s.NormalizedHeaders.Contains("name_en")));

        if (hotelSheet is null)
        {
            return Result<HotelImportResultDto>.Failure(
                AppError.Validation(
                    "missing_hotel_sheet",
                    "Could not find a hotel data worksheet containing 'hotel_name_en'. Please ensure your Excel file includes the hotel data sheet."));
        }

        var roomSheet = sheets.FirstOrDefault(s =>
            !IsDictionaryOrEnumSheet(s) &&
            s.NormalizedHeaders.Contains("room_type_name") &&
            s.NormalizedHeaders.Contains("property_ref"));

        var roomsByRef = new Dictionary<string, List<XlsxRowData>>(StringComparer.OrdinalIgnoreCase);
        if (roomSheet is not null)
        {
            foreach (var rRow in roomSheet.Rows)
            {
                var pRef = rRow.GetFirst("property_ref");
                var rName = rRow.GetFirst("room_type_name");
                if (string.IsNullOrWhiteSpace(pRef) || string.IsNullOrWhiteSpace(rName)) continue;

                if (!roomsByRef.TryGetValue(pRef, out var list))
                {
                    list = [];
                    roomsByRef[pRef] = list;
                }
                list.Add(rRow);
            }
        }

        var allRegions = await regionRepository.GetAllActiveCachedAsync(cancellationToken);
        var regionById = allRegions.ToDictionary(r => r.Id);
        var stateRegions = allRegions.Where(r => r.Level == RegionLevel.StateRegion).ToArray();
        var townships = allRegions.Where(r => r.Level == RegionLevel.Township).ToArray();

        var platformOptions = await catalogOptionRepository.ListPlatformAsync(null, includeInactive: false, cancellationToken);
        var optionLookupByGroup = BuildCatalogOptionLookups(platformOptions);

        // Preload all referenced emails in 1 single batch query (zero per-row DB queries)
        var distinctCandidateEmails = hotelSheet.Rows
            .Select(r => r.GetFirst("reservation_email", "email"))
            .Where(e => !string.IsNullOrWhiteSpace(e))
            .Select(e => ContactNormalizer.TryNormalizeEmail(e, out var clean) ? clean : null)
            .Where(e => e is not null)
            .Select(e => e!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var existingUsersByEmail = await userRepository.GetByEmailsAsync(distinctCandidateEmails, cancellationToken);

        var now = clock.UtcNow;
        var defaultPasswordHash = dryRun ? string.Empty : passwordHasher.Hash(DefaultOwnerPassword);
        var stagedUsersByEmail = new Dictionary<string, User>(StringComparer.OrdinalIgnoreCase);
        var seenEmailsForPreview = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Bulk write buffers (flushed via AddRange / UpdateRange inside a single 'await using' transaction)
        var usersToAdd = new List<User>();
        var usersToUpdate = new Dictionary<Guid, User>();
        var orgsToAdd = new List<Organization>();
        var membersToAdd = new List<OrganizationMember>();
        var mediaToAdd = new List<MediaFile>();
        var propertiesToAdd = new List<Property>();
        var roomsToAdd = new List<RoomType>();

        var previews = new List<HotelImportRowPreviewDto>();
        var importedCount = 0;

        foreach (var row in hotelSheet.Rows)
        {
            var errors = new List<string>();
            var warnings = new List<string>();

            var propertyRef = NullIfEmpty(row.GetFirst("property_ref"));
            var nameEn = row.GetFirst("hotel_name_en", "name_en");
            var nameMy = row.GetFirst("hotel_name_my", "name_my");

            // Skip instructional example rows if completely lacking hotel name & ref
            if (string.IsNullOrWhiteSpace(nameEn) && string.IsNullOrWhiteSpace(nameMy) && propertyRef is null)
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(nameEn))
            {
                errors.Add("Missing required hotel_name_en.");
            }

            if (string.IsNullOrWhiteSpace(nameMy))
            {
                if (!string.IsNullOrWhiteSpace(nameEn))
                {
                    nameMy = nameEn;
                    warnings.Add("hotel_name_my was blank; defaulted to hotel_name_en.");
                }
                else
                {
                    errors.Add("Missing required hotel_name_my.");
                }
            }

            // Owner login email
            var rawEmail = row.GetFirst("reservation_email", "email");
            string? normalizedEmail = null;
            User? existingUser = null;
            var ownerAction = "invalid";

            if (string.IsNullOrWhiteSpace(rawEmail))
            {
                errors.Add("Missing reservation_email (required for business owner login).");
            }
            else if (!ContactNormalizer.TryNormalizeEmail(rawEmail, out var cleanEmail))
            {
                errors.Add($"Invalid reservation_email '{rawEmail}'.");
            }
            else
            {
                normalizedEmail = cleanEmail;
                if (stagedUsersByEmail.TryGetValue(cleanEmail, out var stagedUser))
                {
                    existingUser = stagedUser;
                    ownerAction = "link_batch_owner";
                }
                else if (existingUsersByEmail.TryGetValue(cleanEmail, out var dbUser))
                {
                    existingUser = dbUser;
                    if (existingUser.Audience == UserAudience.InternalStaff)
                    {
                        errors.Add($"Email '{cleanEmail}' belongs to an internal staff account and cannot own a business.");
                    }
                    else
                    {
                        ownerAction = "link_existing";
                    }
                }
                else
                {
                    ownerAction = seenEmailsForPreview.Add(cleanEmail) ? "create_new" : "link_batch_owner";
                }
            }

            // Category & Star Rating
            var rawCategory = row.GetFirst("category", "property_type");
            var propertyType = ParsePropertyCategory(rawCategory, optionLookupByGroup, warnings);

            var rawStars = row.GetFirst("star_rating");
            var starRating = ParseStarRating(rawStars, warnings);

            // Geography resolution
            var rawStateRegion = NullIfEmpty(row.GetFirst("state_region"));
            var rawTownship = NullIfEmpty(row.GetFirst("township"));
            var matchedState = MatchStateRegion(rawStateRegion, stateRegions);
            if (rawStateRegion is not null && matchedState is null)
            {
                warnings.Add($"State/Region '{rawStateRegion}' did not match an active region.");
            }

            var matchedTownship = MatchTownship(rawTownship, matchedState?.Id, townships, regionById);
            if (rawTownship is not null && matchedTownship is null)
            {
                warnings.Add($"Township '{rawTownship}' did not match an active township.");
            }

            // Coordinates
            var latitude = ParseDecimal(row.GetFirst("latitude"), -90m, 90m, "latitude", warnings);
            var longitude = ParseDecimal(row.GetFirst("longitude"), -180m, 180m, "longitude", warnings);

            // Teasers & Descriptions
            var teaserEn = TruncateWithWarning(NullIfEmpty(row.GetFirst("teaser_en", "short_teaser_en")), 250, "teaser_en", warnings);
            var teaserMy = TruncateWithWarning(NullIfEmpty(row.GetFirst("teaser_my", "short_teaser_my")), 250, "teaser_my", warnings);
            var descEn = NullIfEmpty(row.GetFirst("description_en"));
            var descMy = NullIfEmpty(row.GetFirst("description_my"));

            // Address & Contact
            var addressEn = TruncateWithWarning(NullIfEmpty(row.GetFirst("address_en")), 500, "address_en", warnings);
            var addressMy = TruncateWithWarning(NullIfEmpty(row.GetFirst("address_my")), 500, "address_my", warnings);
            var phone = TruncateWithWarning(NullIfEmpty(row.GetFirst("phone")), 50, "phone", warnings);
            var website = TruncateWithWarning(NullIfEmpty(row.GetFirst("website")), 500, "website", warnings);

            // Times & Years
            var checkIn = ParseTime(row.GetFirst("check_in_from"), "check_in_from", warnings);
            var checkOut = ParseTime(row.GetFirst("check_out_by"), "check_out_by", warnings);
            var builtYear = ParseYear(row.GetFirst("built_year"), now.Year + 1, "built_year", warnings);
            var renovatedYear = ParseYear(row.GetFirst("renovated_year"), now.Year + 1, "renovated_year", warnings);

            // Social Links
            var socialLinks = new Dictionary<string, string>();
            AddIfNotEmpty(socialLinks, "facebook", row.GetFirst("facebook_url"));
            AddIfNotEmpty(socialLinks, "instagram", row.GetFirst("instagram_url"));
            AddIfNotEmpty(socialLinks, "tiktok", row.GetFirst("tik_tok_url", "tiktok_url"));
            AddIfNotEmpty(socialLinks, "telegram", row.GetFirst("telegram_url"));
            var socialLinksJson = socialLinks.Count > 0 ? CatalogMappings.SerializeJson(socialLinks) : null;

            // Multi-choice Catalog Options
            var amenities = MapMultiChoices(
                row.GetFirst("amenities"),
                "hotel_amenity",
                HotelAmenityAliases,
                optionLookupByGroup);

            var accessibilityAndSafety = MapMultiChoices(
                    row.GetFirst("accessibility"),
                    "safety_accessibility",
                    SafetyAccessibilityAliases,
                    optionLookupByGroup)
                .Concat(MapMultiChoices(
                    row.GetFirst("safety"),
                    "safety_accessibility",
                    SafetyAccessibilityAliases,
                    optionLookupByGroup))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var paymentMethods = MapMultiChoices(
                row.GetFirst("payment_methods"),
                "payment_method",
                PaymentAliases,
                optionLookupByGroup);

            var cancellationCode = MapSingleChoice(
                row.GetFirst("cancellation_classification"),
                "cancellation_policy",
                CancellationAliases,
                optionLookupByGroup);

            var houseRulesEn = NullIfEmpty(row.GetFirst("cancellation_policy_en"));
            var houseRulesMy = NullIfEmpty(row.GetFirst("cancellation_policy_my"));

            // Licensing
            var licenseNo = TruncateWithWarning(NullIfEmpty(row.GetFirst("ministry_license_no")), 120, "ministry_license_no", warnings);
            var licenseExpiry = ParseDate(row.GetFirst("license_expiry_date"), "license_expiry_date", warnings);
            var dicaNo = TruncateWithWarning(NullIfEmpty(row.GetFirst("dica_registration_no")), 120, "dica_registration_no", warnings);

            var linkedRoomRows = propertyRef is not null && roomsByRef.TryGetValue(propertyRef, out var rList)
                ? rList
                : [];

            var isValid = errors.Count == 0;
            Guid? createdOrgId = null;
            Guid? createdPropId = null;

            if (isValid && !dryRun && normalizedEmail is not null)
            {
                var ownerUser = existingUser;
                if (ownerUser is null)
                {
                    ownerUser = new User
                    {
                        Id = Guid.NewGuid(),
                        Email = normalizedEmail,
                        PasswordHash = defaultPasswordHash,
                        DisplayName = nameEn.Trim(),
                        Audience = UserAudience.OrganizationUser,
                        Status = UserStatus.Active,
                        EmailVerified = true,
                        Locale = "en",
                        CreatedAt = now
                    };
                    usersToAdd.Add(ownerUser);
                    stagedUsersByEmail[normalizedEmail] = ownerUser;
                }
                else
                {
                    if (ownerUser.Audience == UserAudience.PublicUser)
                    {
                        ownerUser.Audience = UserAudience.OrganizationUser;
                        usersToUpdate[ownerUser.Id] = ownerUser;
                    }
                    stagedUsersByEmail[normalizedEmail] = ownerUser;
                }

                var org = new Organization
                {
                    Id = Guid.NewGuid(),
                    Category = StakeholderCategory.Accommodation,
                    Status = verifyImmediately ? OrganizationStatus.Verified : OrganizationStatus.PendingVerification,
                    LegalNameEn = nameEn.Trim(),
                    LegalNameMy = nameMy.Trim(),
                    YearEstablished = builtYear,
                    RegionId = matchedState?.Id,
                    TownshipId = matchedTownship?.Id,
                    AddressEn = addressEn,
                    AddressMy = addressMy,
                    Phone = phone,
                    Email = normalizedEmail,
                    Website = website,
                    SocialLinksJson = socialLinksJson,
                    LicenseNumber = licenseNo ?? propertyRef,
                    CreatedByUserId = actor.UserId,
                    ApprovedByUserId = verifyImmediately ? actor.UserId : null,
                    ApprovedAt = verifyImmediately ? now : null,
                    CreatedAt = now
                };

                orgsToAdd.Add(org);
                membersToAdd.Add(new OrganizationMember
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = org.Id,
                    UserId = ownerUser.Id,
                    InvitedEmail = ownerUser.Email,
                    Role = OrganizationMemberRole.Owner,
                    Permissions = OrganizationPermissions.All.ToArray(),
                    Status = OrganizationMemberStatus.Active,
                    CreatedAt = now
                });

                // Optional external https:// media links from Excel columns
                var logoMediaId = StageExternalMediaIfUrl(row.GetFirst("logo_asset"), org.Id, actor.UserId, MediaCategory.Logo, now, mediaToAdd);
                var coverMediaId = StageExternalMediaIfUrl(row.GetFirst("hotel_cover_photo_asset"), org.Id, actor.UserId, MediaCategory.Cover, now, mediaToAdd);
                var licenseMediaId = StageExternalMediaIfUrl(row.GetFirst("license_scan_asset"), org.Id, actor.UserId, MediaCategory.Document, now, mediaToAdd);
                var galleryMediaIds = StageExternalMediaUrls(
                    row.GetAll("hotel_gallery_photo", "exterior_facilities_photos"),
                    org.Id,
                    actor.UserId,
                    MediaCategory.Gallery,
                    now,
                    mediaToAdd);

                if (logoMediaId.HasValue)
                {
                    org.LogoMediaId = logoMediaId;
                }

                var property = new Property
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = org.Id,
                    RegionId = matchedState?.Id,
                    TownshipId = matchedTownship?.Id,
                    Status = ListingStatus.Draft,
                    NameEn = nameEn.Trim(),
                    NameMy = nameMy.Trim(),
                    ShortTeaserEn = teaserEn,
                    ShortTeaserMy = teaserMy,
                    DescriptionEn = descEn,
                    DescriptionMy = descMy,
                    PropertyType = propertyType,
                    StarRating = starRating,
                    BuiltYear = builtYear,
                    RenovatedYear = renovatedYear,
                    AddressEn = addressEn,
                    AddressMy = addressMy,
                    Latitude = latitude,
                    Longitude = longitude,
                    Phone = phone,
                    Email = normalizedEmail,
                    Website = website,
                    SocialLinksJson = socialLinksJson,
                    CheckInTime = checkIn,
                    CheckOutTime = checkOut,
                    Amenities = amenities,
                    AccessibilityFeatures = accessibilityAndSafety,
                    CancellationPolicy = cancellationCode,
                    PaymentMethods = paymentMethods,
                    HouseRulesEn = houseRulesEn,
                    HouseRulesMy = houseRulesMy,
                    LogoMediaId = logoMediaId,
                    CoverMediaId = coverMediaId,
                    GalleryMediaIds = galleryMediaIds,
                    LicenseNumber = licenseNo,
                    LicenseExpiryDate = licenseExpiry,
                    BusinessRegistrationNo = dicaNo,
                    LicenseMediaId = licenseMediaId,
                    CreatedAt = now
                };

                propertiesToAdd.Add(property);

                foreach (var rRow in linkedRoomRows)
                {
                    var roomNameEn = rRow.GetFirst("room_type_name");
                    if (string.IsNullOrWhiteSpace(roomNameEn)) continue;

                    var roomNameMy = NullIfEmpty(rRow.GetFirst("room_type_name_my")) ?? roomNameEn;
                    var totalUnits = ParsePositiveInt(rRow.GetFirst("total_room_units"), defaultVal: 1);
                    var maxAdults = ParsePositiveInt(rRow.GetFirst("max_adults"), defaultVal: 2);
                    var maxChildren = Math.Max(0, ParseIntOrZero(rRow.GetFirst("max_children")));
                    var roomAmenities = MapMultiChoices(
                        rRow.GetFirst("in_room_amenities"),
                        "in_room_amenity",
                        InRoomAmenityAliases,
                        optionLookupByGroup);
                    var roomPhotoIds = StageExternalMediaUrls(
                        rRow.GetAll("room_photos"),
                        org.Id,
                        actor.UserId,
                        MediaCategory.Gallery,
                        now,
                        mediaToAdd);

                    roomsToAdd.Add(new RoomType
                    {
                        Id = Guid.NewGuid(),
                        PropertyId = property.Id,
                        Status = ListingStatus.Published,
                        NameEn = roomNameEn.Trim(),
                        NameMy = roomNameMy.Trim(),
                        TotalRooms = totalUnits,
                        MaxAdults = maxAdults,
                        MaxChildren = maxChildren,
                        MaxGuests = Math.Max(1, maxAdults + maxChildren),
                        BasePrice = 0m,
                        Currency = "MMK",
                        BreakfastIncluded = amenities.Contains("complimentary_breakfast", StringComparer.OrdinalIgnoreCase),
                        Amenities = roomAmenities,
                        GalleryMediaIds = roomPhotoIds,
                        CreatedAt = now
                    });
                }

                createdOrgId = org.Id;
                createdPropId = property.Id;
                importedCount++;
            }

            previews.Add(new HotelImportRowPreviewDto(
                RowNumber: row.RowNumber,
                PropertyRef: propertyRef,
                HotelNameEn: nameEn,
                HotelNameMy: nameMy,
                Category: propertyType.ToString(),
                StarRating: starRating,
                StateRegionInput: rawStateRegion,
                ResolvedRegionName: matchedState?.NameEn,
                TownshipInput: rawTownship,
                ResolvedTownshipName: matchedTownship?.NameEn,
                OwnerEmail: normalizedEmail ?? NullIfEmpty(rawEmail),
                OwnerAccountAction: ownerAction,
                AmenityCount: amenities.Length,
                RoomTypeCount: linkedRoomRows.Count,
                IsValid: isValid,
                Errors: errors,
                Warnings: warnings,
                CreatedOrganizationId: createdOrgId,
                CreatedPropertyId: createdPropId));
        }

        if (!dryRun && importedCount > 0)
        {
            await using var tx = await unitOfWork.BeginTransactionAsync(cancellationToken);

            if (usersToAdd.Count > 0) userRepository.AddRange(usersToAdd);
            if (usersToUpdate.Count > 0) userRepository.UpdateRange(usersToUpdate.Values);
            if (orgsToAdd.Count > 0) organizationRepository.AddRange(orgsToAdd);
            if (membersToAdd.Count > 0) organizationRepository.AddMembersRange(membersToAdd);
            if (mediaToAdd.Count > 0) mediaRepository.AddRange(mediaToAdd);
            if (propertiesToAdd.Count > 0) hotelRepository.AddPropertiesRange(propertiesToAdd);
            if (roomsToAdd.Count > 0) hotelRepository.AddRoomTypesRange(roomsToAdd);

            auditService.Record(
                actor.UserId,
                "organization.hotels_imported",
                "Organization",
                "bulk",
                details: new
                {
                    Sheet = hotelSheet.Name,
                    ImportedCount = importedCount,
                    VerifyImmediately = verifyImmediately
                });

            await unitOfWork.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
        }

        var validRows = previews.Count(p => p.IsValid);
        var errorRows = previews.Count - validRows;

        return Result<HotelImportResultDto>.Success(new HotelImportResultDto(
            DryRun: dryRun,
            DetectedHotelSheet: hotelSheet.Name,
            DetectedRoomSheet: roomSheet?.Name,
            TotalRows: previews.Count,
            ValidRows: validRows,
            ErrorRows: errorRows,
            ImportedCount: importedCount,
            DefaultPassword: DefaultOwnerPassword,
            Rows: previews));
    }

    private static Guid? StageExternalMediaIfUrl(
        string? raw,
        Guid organizationId,
        Guid actorUserId,
        MediaCategory category,
        DateTimeOffset now,
        List<MediaFile> buffer)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var candidate = raw.Split([',', ';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .FirstOrDefault(IsHttpUrl);
        if (candidate is null) return null;

        var media = new MediaFile
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            UploadedByUserId = actorUserId,
            Category = category,
            IsExternalLink = true,
            StoragePathOrUrl = candidate,
            OriginalFileName = Path.GetFileName(Uri.TryCreate(candidate, UriKind.Absolute, out var u) ? u.LocalPath : candidate),
            ContentType = "image/jpeg",
            SizeBytes = 0,
            CreatedAt = now
        };
        buffer.Add(media);
        return media.Id;
    }

    private static Guid[] StageExternalMediaUrls(
        IReadOnlyList<string> rawValues,
        Guid organizationId,
        Guid actorUserId,
        MediaCategory category,
        DateTimeOffset now,
        List<MediaFile> buffer)
    {
        var urls = rawValues
            .SelectMany(v => v.Split([',', ';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Where(IsHttpUrl)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (urls.Length == 0) return [];

        var ids = new List<Guid>(urls.Length);
        foreach (var url in urls)
        {
            var media = new MediaFile
            {
                Id = Guid.NewGuid(),
                OrganizationId = organizationId,
                UploadedByUserId = actorUserId,
                Category = category,
                IsExternalLink = true,
                StoragePathOrUrl = url,
                OriginalFileName = Path.GetFileName(Uri.TryCreate(url, UriKind.Absolute, out var u) ? u.LocalPath : url),
                ContentType = "image/jpeg",
                SizeBytes = 0,
                CreatedAt = now
            };
            buffer.Add(media);
            ids.Add(media.Id);
        }

        return ids.ToArray();
    }

    private static bool IsHttpUrl(string value) =>
        Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    private static bool IsDictionaryOrEnumSheet(XlsxSheetData sheet) =>
        sheet.NormalizedHeaders.Contains("column_key") ||
        sheet.NormalizedHeaders.Contains("field_key") ||
        sheet.Name.Contains("Dictionary", StringComparison.OrdinalIgnoreCase) ||
        sheet.Name.Contains("Choices", StringComparison.OrdinalIgnoreCase);

    private static Dictionary<string, Dictionary<string, string>> BuildCatalogOptionLookups(
        IReadOnlyList<CatalogOption> options)
    {
        var byGroup = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var opt in options)
        {
            if (!byGroup.TryGetValue(opt.Group, out var map))
            {
                map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                byGroup[opt.Group] = map;
            }

            map[opt.Code] = opt.Code;
            map[opt.NameEn.Trim()] = opt.Code;
            map[NormalizeTokenKey(opt.NameEn)] = opt.Code;
            if (!string.IsNullOrWhiteSpace(opt.NameMy))
            {
                map[opt.NameMy.Trim()] = opt.Code;
            }
        }

        return byGroup;
    }

    private static AccommodationType ParsePropertyCategory(
        string? raw,
        Dictionary<string, Dictionary<string, string>> optionLookupByGroup,
        List<string> warnings)
    {
        if (string.IsNullOrWhiteSpace(raw)) return AccommodationType.Hotel;
        var trimmed = raw.Trim();

        if (CategoryAliases.TryGetValue(trimmed, out var mapped))
        {
            return mapped;
        }

        if (Enum.TryParse<AccommodationType>(trimmed.Replace(" ", "").Replace("-", ""), ignoreCase: true, out var parsed))
        {
            return parsed;
        }

        if (optionLookupByGroup.TryGetValue("property_category", out var groupMap) &&
            (groupMap.TryGetValue(trimmed, out var code) || groupMap.TryGetValue(NormalizeTokenKey(trimmed), out code)) &&
            Enum.TryParse<AccommodationType>(code, ignoreCase: true, out var fromOption))
        {
            return fromOption;
        }

        warnings.Add($"Unknown category '{trimmed}'; defaulted to Hotel.");
        return AccommodationType.Hotel;
    }

    private static int? ParseStarRating(string? raw, List<string> warnings)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var cleaned = raw.Trim();
        if (cleaned.Contains("unrated", StringComparison.OrdinalIgnoreCase) ||
            cleaned.Contains("none", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var numPart = cleaned.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0].TrimEnd('★', '*');
        if (decimal.TryParse(numPart, NumberStyles.Float, CultureInfo.InvariantCulture, out var dec))
        {
            if (dec <= 0m) return null;
            var rounded = Math.Clamp((int)Math.Round(dec, MidpointRounding.AwayFromZero), 1, 5);
            if (rounded != dec)
            {
                warnings.Add($"Star rating '{cleaned}' rounded to {rounded}★.");
            }
            return rounded;
        }

        warnings.Add($"Could not parse star_rating '{cleaned}'; set to Unrated.");
        return null;
    }

    private static Region? MatchStateRegion(string? raw, IReadOnlyList<Region> stateRegions)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var key = NormalizeGeoName(raw);
        if (string.IsNullOrEmpty(key)) return null;

        return stateRegions.FirstOrDefault(r =>
            NormalizeGeoName(r.NameEn) == key ||
            r.NameMy.Trim() == raw.Trim() ||
            NormalizeGeoName(r.NameEn).StartsWith(key, StringComparison.Ordinal) ||
            key.StartsWith(NormalizeGeoName(r.NameEn), StringComparison.Ordinal));
    }

    private static Region? MatchTownship(
        string? raw,
        Guid? stateRegionId,
        IReadOnlyList<Region> townships,
        IReadOnlyDictionary<Guid, Region> regionById)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var key = NormalizeGeoName(raw);
        if (string.IsNullOrEmpty(key)) return null;

        var candidates = stateRegionId.HasValue
            ? townships.Where(t => BelongsToAncestor(t, stateRegionId.Value, regionById)).ToArray()
            : townships;

        var match = FindGeoMatch(raw, key, candidates);
        if (match is null && stateRegionId.HasValue)
        {
            match = FindGeoMatch(raw, key, townships);
        }

        return match;
    }

    private static Region? FindGeoMatch(string raw, string key, IReadOnlyList<Region> candidates) =>
        candidates.FirstOrDefault(t =>
            NormalizeGeoName(t.NameEn) == key ||
            t.NameMy.Trim() == raw.Trim())
        ?? candidates.FirstOrDefault(t =>
            NormalizeGeoName(t.NameEn).Contains(key, StringComparison.Ordinal) ||
            key.Contains(NormalizeGeoName(t.NameEn), StringComparison.Ordinal));

    private static bool BelongsToAncestor(
        Region node,
        Guid ancestorId,
        IReadOnlyDictionary<Guid, Region> regionById)
    {
        var currentParentId = node.ParentId;
        var guard = 0;
        while (currentParentId.HasValue && guard++ < 6)
        {
            if (currentParentId.Value == ancestorId) return true;
            if (!regionById.TryGetValue(currentParentId.Value, out var parent)) break;
            currentParentId = parent.ParentId;
        }

        return false;
    }

    private static string NormalizeGeoName(string raw)
    {
        var lower = raw.Trim().ToLowerInvariant()
            .Replace("union territory", "")
            .Replace("region", "")
            .Replace("state", "")
            .Replace("township", "")
            .Replace("naypyidaw", "naypyitaw");

        var sb = new StringBuilder(lower.Length);
        foreach (var ch in lower)
        {
            if (char.IsLetterOrDigit(ch))
            {
                sb.Append(ch);
            }
        }

        // Handle common Myanmar romanization variant Botataung / Botahtaung
        return sb.ToString().Replace("botahtaung", "botataung");
    }

    private static string[] MapMultiChoices(
        string? raw,
        string optionGroup,
        IReadOnlyDictionary<string, string> aliases,
        IReadOnlyDictionary<string, Dictionary<string, string>> optionLookupByGroup)
    {
        if (string.IsNullOrWhiteSpace(raw)) return [];
        var tokens = raw.Split([',', ';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var codes = new List<string>();

        optionLookupByGroup.TryGetValue(optionGroup, out var groupMap);

        foreach (var token in tokens)
        {
            var mapped = ResolveChoiceCode(token, aliases, groupMap);
            if (!string.IsNullOrWhiteSpace(mapped) && !codes.Contains(mapped, StringComparer.OrdinalIgnoreCase))
            {
                codes.Add(mapped);
            }
        }

        return codes.ToArray();
    }

    private static string? MapSingleChoice(
        string? raw,
        string optionGroup,
        IReadOnlyDictionary<string, string> aliases,
        IReadOnlyDictionary<string, Dictionary<string, string>> optionLookupByGroup)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        optionLookupByGroup.TryGetValue(optionGroup, out var groupMap);
        return ResolveChoiceCode(raw.Trim(), aliases, groupMap);
    }

    private static string ResolveChoiceCode(
        string token,
        IReadOnlyDictionary<string, string> aliases,
        IReadOnlyDictionary<string, string>? groupMap)
    {
        var trimmed = token.Trim();
        if (string.IsNullOrEmpty(trimmed)) return string.Empty;

        if (aliases.TryGetValue(trimmed, out var aliased)) return aliased;

        // Strip trailing parenthetical hint like "Free On-site Parking (Parking)"
        var parenIdx = trimmed.IndexOf('(');
        var withoutParen = parenIdx > 0 ? trimmed[..parenIdx].Trim() : trimmed;
        if (aliases.TryGetValue(withoutParen, out aliased)) return aliased;

        if (groupMap is not null)
        {
            if (groupMap.TryGetValue(trimmed, out var code)) return code;
            if (groupMap.TryGetValue(withoutParen, out code)) return code;
            if (groupMap.TryGetValue(NormalizeTokenKey(withoutParen), out code)) return code;
        }

        return ToSnakeCode(withoutParen);
    }

    private static string NormalizeTokenKey(string value)
    {
        var sb = new StringBuilder(value.Length);
        foreach (var ch in value.ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(ch))
            {
                sb.Append(ch);
            }
        }
        return sb.ToString();
    }

    private static string ToSnakeCode(string value) =>
        XlsxWorkbookReader.NormalizeHeader(value);

    private static decimal? ParseDecimal(string? raw, decimal min, decimal max, string field, List<string> warnings)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        if (decimal.TryParse(raw.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var val) &&
            val >= min && val <= max)
        {
            return Math.Round(val, 6);
        }

        warnings.Add($"Ignored invalid {field} '{raw}'.");
        return null;
    }

    private static short? ParseYear(string? raw, int maxYear, string field, List<string> warnings)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        if (double.TryParse(raw.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var num))
        {
            var yr = (int)Math.Round(num);
            if (yr >= 1800 && yr <= maxYear)
            {
                return (short)yr;
            }
        }

        warnings.Add($"Ignored invalid {field} '{raw}'.");
        return null;
    }

    private static TimeOnly? ParseTime(string? raw, string field, List<string> warnings)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var trimmed = raw.Trim();

        if (TimeOnly.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedTime))
        {
            return parsedTime;
        }

        // Excel stores time cells as fractional day numbers (e.g., 14:00 = 0.5833333333, 12:00 = 0.5)
        if (double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out var serial) &&
            serial >= 0d && serial < 1.5d)
        {
            var frac = serial % 1.0d;
            var totalMinutes = (int)Math.Round(frac * 24d * 60d) % (24 * 60);
            return new TimeOnly(totalMinutes / 60, totalMinutes % 60);
        }

        warnings.Add($"Ignored invalid {field} '{raw}'.");
        return null;
    }

    private static DateOnly? ParseDate(string? raw, string field, List<string> warnings)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var trimmed = raw.Trim();

        if (DateOnly.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
        {
            return parsedDate;
        }

        // Excel serial date (days since 1899-12-30)
        if (double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out var serial) &&
            serial is > 20000d and < 80000d)
        {
            var dt = new DateTime(1899, 12, 30).AddDays(serial);
            return DateOnly.FromDateTime(dt);
        }

        warnings.Add($"Ignored invalid {field} '{raw}'.");
        return null;
    }

    private static int ParsePositiveInt(string? raw, int defaultVal) =>
        double.TryParse(raw?.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var d) && d >= 1
            ? (int)Math.Round(d)
            : defaultVal;

    private static int ParseIntOrZero(string? raw) =>
        double.TryParse(raw?.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var d)
            ? (int)Math.Round(d)
            : 0;

    private static string? TruncateWithWarning(string? value, int maxLen, string field, List<string> warnings)
    {
        if (value is null || value.Length <= maxLen) return value;
        warnings.Add($"{field} exceeded {maxLen} characters and was truncated.");
        return value[..maxLen];
    }

    private static string? NullIfEmpty(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static void AddIfNotEmpty(Dictionary<string, string> dict, string key, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            dict[key] = value.Trim();
        }
    }
}
