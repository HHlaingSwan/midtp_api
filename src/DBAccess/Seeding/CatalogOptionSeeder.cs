using Idtp.DBAccess.Context;
using Idtp.Entity.Entities;
using Idtp.Service.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Idtp.DBAccess.Seeding;

public static class CatalogOptionSeeder
{
    private sealed record SeedRow(
        string Group,
        string? SubGroup,
        string Code,
        string NameEn,
        string NameMy,
        int SortOrder);

    private static readonly SeedRow[] DefaultOptions =
    [
        // 1. Property Categories (7)
        new("property_category", null, "Hotel", "Hotel", "ဟိုတယ်", 1),
        new("property_category", null, "Resort", "Resort", "အပန်းဖြေစခန်း", 2),
        new("property_category", null, "Guesthouse", "Bed & Breakfast / Guest House", "တည်းခိုခန်း", 3),
        new("property_category", null, "BoutiqueHotel", "Boutique Hotel", "သွင်ပြင်ထူးခြားသည့် ဟိုတယ်များ", 4),
        new("property_category", null, "EcoLodge", "Eco-Lodge / Forest Lodge", "သဘာဝအခြေပြု တည်းခိုစခန်း", 5),
        new("property_category", null, "ServicedApartment", "Serviced Apartment", "ဝန်ဆောင်မှုပါသည့် လူနေတိုက်ခန်းများ", 6),
        new("property_category", null, "Glamping", "Glamping / Camp Site", "စခန်းချ တည်းခိုနေရာ", 7),

        // 2. Hotel Amenities & Services (4 SubGroups, 17 items)
        new("hotel_amenity", "internet_business", "free_high_speed_wifi", "Free High-Speed Wi-Fi", "အခမဲ့ မြန်နှုန်းမြင့် ဝိုင်ဖိုင်", 1),
        new("hotel_amenity", "internet_business", "business_center", "Business Center", "စီးပွားရေး ဝန်ဆောင်မှု ဗဟိုဌာန", 2),

        new("hotel_amenity", "dining_cuisine", "onsite_restaurant", "On-site Restaurant", "စားသောက်ဆိုင်", 3),
        new("hotel_amenity", "dining_cuisine", "bar_lounge", "Bar / Lounge", "အဖျော်ယမကာ သုံးဆောင်ရာနှင့် နားနေခန်း", 4),
        new("hotel_amenity", "dining_cuisine", "room_service_24h", "24-Hour Room Service", "၂၄ နာရီ အခန်းအတွင်း အစားအသောက်ဝန်ဆောင်မှု", 5),
        new("hotel_amenity", "dining_cuisine", "complimentary_breakfast", "Complimentary Breakfast", "နံနက်စာ ပါဝင်သော ဝန်ဆောင်မှု", 6),
        new("hotel_amenity", "dining_cuisine", "halal_food", "Halal Food Available", "Halal အစားအသောက် ရရှိနိုင်မှု", 7),
        new("hotel_amenity", "dining_cuisine", "vegetarian_vegan", "Vegetarian / Vegan Options", "သားသတ်လွတ် အစားအသောက်", 8),

        new("hotel_amenity", "recreation_wellness", "swimming_pool", "Outdoor / Indoor Swimming Pool", "ရေကူးကန်", 9),
        new("hotel_amenity", "recreation_wellness", "fitness_gym", "Fitness Center / Gym", "အားကစားခန်းမ", 10),
        new("hotel_amenity", "recreation_wellness", "spa_massage", "Spa & Massage", "အလှအပ နှင့် ကျန်းမာရေး နှိပ်နယ်ခန်း", 11),
        new("hotel_amenity", "recreation_wellness", "garden_terrace", "Garden / Sun Terrace", "ပန်းခြံ / အပန်းဖြေ ဥယျာဉ်", 12),

        new("hotel_amenity", "general_services", "front_desk_24h", "24-Hour Front Desk", "၂၄ နာရီ ဧည့်ကြိုဌာန", 13),
        new("hotel_amenity", "general_services", "airport_shuttle", "Airport Transportation / Shuttle", "လေဆိပ် အကြို/အပို့ ဝန်ဆောင်မှု", 14),
        new("hotel_amenity", "general_services", "free_parking", "Free On-site Parking", "အခမဲ့ မော်တော်ယာဉ် ရပ်နားစခန်း", 15),
        new("hotel_amenity", "general_services", "ev_charging", "EV Charging Station", "လျှပ်စစ်ကား အားသွင်းစနစ်", 16),
        new("hotel_amenity", "general_services", "laundry_dry_cleaning", "Laundry / Dry Cleaning", "အဝတ်လျှော် ဝန်ဆောင်မှု", 17),

        // 3. In-Room Amenities (9 items)
        new("in_room_amenity", null, "air_conditioning", "Air Conditioning", "လေအေးပေးစက်", 1),
        new("in_room_amenity", null, "free_wifi", "Free Wi-Fi", "အခမဲ့ ဝိုင်ဖိုင်", 2),
        new("in_room_amenity", null, "flat_screen_tv", "Flat-screen TV with Cable", "တီဗွီ", 3),
        new("in_room_amenity", null, "mini_bar_fridge", "Mini Bar / Refrigerator", "ရေခဲသေတ္တာ အသေး", 4),
        new("in_room_amenity", null, "safe_box", "In-room Safe Box", "မီးခံသေတ္တာ", 5),
        new("in_room_amenity", null, "private_bathroom_bathtub", "Private Bathroom & Bathtub", "သီးသန့် ရေချိုးခန်း/ ရေချိုးကန်", 6),
        new("in_room_amenity", null, "private_balcony", "Private Balcony / Terrace", "သီးသန့် ဝရန်တာ", 7),
        new("in_room_amenity", null, "coffee_tea_kettle", "Coffee / Tea Maker & Electric Kettle", "ကော်ဖီ/လက်ဖက်ရည်ဖျော်စက်နှင့် လျှပ်စစ်ရေနွေးအိုး", 8),
        new("in_room_amenity", null, "emergency_light_kit", "Emergency Light, Lighter & Candles", "အရေးပေါ် ဓာတ်မီး၊ မီးခြစ် နှင့် ဖယောင်းတိုင်များ", 9),

        // 4. Cancellation Policies (3 items)
        new("cancellation_policy", null, "free_cancellation", "Free Cancellation", "အခမဲ့ ပယ်ဖျက်ခွင့်", 1),
        new("cancellation_policy", null, "non_refundable", "Non-refundable", "ငွေပြန်မအမ်းနိုင်", 2),
        new("cancellation_policy", null, "partially_refundable", "Partially Refundable", "တစ်စိတ်တစ်ပိုင်း ပြန်အမ်းနိုင်", 3),

        // 5. Accepted Payment Methods (3 items)
        new("payment_method", null, "cash_mmk_usd", "Cash (MMK / USD)", "ငွေသား (ကျပ် / ဒေါ်လာ)", 1),
        new("payment_method", null, "international_cards", "International Cards (Visa / MasterCard / JCB)", "နိုင်ငံတကာ ကတ်များ (Visa / MasterCard / JCB)", 2),
        new("payment_method", null, "local_mobile_wallet", "Local Mobile Wallet (MMQR / KBZPay / WavePay / AYA Pay / CB Pay)", "ပြည်တွင်း မိုဘိုင်းပိုက်ဆံအိတ်များ (MMQR / KBZPay / WavePay / AYA Pay / CB Pay)", 3),

        // 6. Safety & Accessibility Features (5 items)
        new("safety_accessibility", null, "wheelchair_accessible", "Wheelchair Accessible Entrance", "ဘီးတပ်ကုလားထိုင် သွားလာနိုင်မှု", 1),
        new("safety_accessibility", null, "elevator_lift", "Elevator / Lift Access", "ဓာတ်လှေကားစနစ်", 2),
        new("safety_accessibility", null, "cctv_security_24_7", "24/7 CCTV & Security", "၂၄ နာရီ CCTV လုံခြုံရေး", 3),
        new("safety_accessibility", null, "fire_safety_exit_maps", "Fire Safety & Emergency Exit Maps", "မီးဘေးလွတ်ရာ ပေါက်နှင့် မြေပုံ", 4),
        new("safety_accessibility", null, "first_aid_kit", "First Aid Kit Available", "ရှေးဦးပြုစုခြင်း ဆေးသေတ္တာ", 5),

        // 7. Standard Bed Types (Option A)
        new("bed_type", null, "single_bed", "Single Bed", "တစ်ယောက်အိပ် ကုတင်", 1),
        new("bed_type", null, "double_bed", "Double Bed", "နှစ်ယောက်အိပ် ကုတင်", 2),
        new("bed_type", null, "twin_beds", "Twin Beds", "တစ်ယောက်အိပ် ကုတင် ၂ လုံး", 3),
        new("bed_type", null, "queen_bed", "Queen Bed", "Queen ကုတင်", 4),
        new("bed_type", null, "king_bed", "King Bed", "King ကုတင်", 5),
        new("bed_type", null, "super_king_bed", "Super King Bed", "Super King ကုတင်", 6),
        new("bed_type", null, "sofa_bed", "Sofa Bed", "ဆိုဖာ ကုတင်", 7),
        new("bed_type", null, "bunk_bed", "Bunk Bed", "နှစ်ထပ် ကုတင်", 8),

        // 8. Standard Room Categories (Option A)
        new("room_category", null, "standard", "Standard", "စံအဆင့် (Standard)", 1),
        new("room_category", null, "superior", "Superior", "အဆင့်မြင့် (Superior)", 2),
        new("room_category", null, "deluxe", "Deluxe", "ဒီလပ်စ် (Deluxe)", 3),
        new("room_category", null, "executive", "Executive", "အမှုဆောင်အဆင့် (Executive)", 4),
        new("room_category", null, "junior_suite", "Junior Suite", "ဂျူနီယာ ဆွိ (Junior Suite)", 5),
        new("room_category", null, "suite", "Suite", "ဆွိအခန်း (Suite)", 6),
        new("room_category", null, "family_room", "Family Room", "မိသားစုအခန်း (Family Room)", 7),
        new("room_category", null, "villa_bungalow", "Villa / Bungalow", "ဗီလာ / ဘန်ဂလို", 8),

        // 9. Dining Establishment Categories (7 items - OTA: DIN)
        new("dining_category", null, "fine_dining", "Fine Dining", "အဆင့်မြင့် စားသောက်ဆိုင်", 1),
        new("dining_category", null, "casual_family", "Casual Dining / Family Restaurant", "ပုံမှန်စားသောက်ဆိုင် / မိသားစုနှင့်အတူ စားသောက်နိုင်သော စားသောက်ဆိုင်", 2),
        new("dining_category", null, "traditional_ethnic", "Traditional / Ethnic Cuisine", "မြန်မာ ရိုးရာ / တိုင်းရင်းသား ဟင်းလျာဆိုင်", 3),
        new("dining_category", null, "cafe_bakery_bistro", "Cafe, Bakery & Bistro", "ကော်ဖီ၊ မုန့်တိုက်နှင့် စားသောက်ဆိုင်ငယ်", 4),
        new("dining_category", null, "buffet", "Buffet Restaurant", "ဘူဖေး စားသောက်ဆိုင်", 5),
        new("dining_category", null, "pub_bar_grill", "Pub, Bar & Grill", "ဘားနှင့် အကင်ဆိုင်", 6),
        new("dining_category", null, "street_food_court", "Street Food Stand / Food Court Stall", "လမ်းဘေးစာ / စားသောက်ဆိုင်တန်း", 7),

        // 10. Cuisine Types Offered (6 items - OTA: DIN)
        new("cuisine_type", null, "myanmar_traditional", "Myanmar Traditional", "မြန်မာ ရိုးရာဟင်းလျာ", 1),
        new("cuisine_type", null, "asian_cuisine", "Asian — Chinese / Thai / Japanese / Korean / Indian", "အရှေ့တိုင်း အစားအစာများ — တရုတ်၊ ထိုင်း၊ ဂျပန်၊ ကိုရီးယားနှင့် အိန္ဒိယအစားအစာများ", 2),
        new("cuisine_type", null, "western_european", "Western & European", "ဥရောပနှင့် အနောက်တိုင်း ဟင်းလျာ", 3),
        new("cuisine_type", null, "seafood_special", "Seafood Special", "အထူး ပင်လယ်စာများ", 4),
        new("cuisine_type", null, "vegetarian_vegan", "Vegetarian / Vegan Options", "သက်သတ်လွတ် ဟင်းလျာ", 5),
        new("cuisine_type", null, "halal_certified", "Halal Certified", "ဟာလာလ် အသိအမှတ်ပြု အစားအသောက်", 6),

        // 11. Dining Amenities Checklist (8 items - OTA: DIN)
        new("dining_amenity", null, "free_wifi", "Free Wi-Fi", "အခမဲ့ ဝိုင်ဖိုင်", 1),
        new("dining_amenity", null, "air_conditioned", "Air Conditioned Dining Area", "လေအေးပေးစက် ပါဝင်သော စားသောက်ခန်း", 2),
        new("dining_amenity", null, "outdoor_garden_terrace", "Outdoor / Garden / Terrace Seating", "ပြင်ပ ပန်းခြံ / ဝရန်တာ ထိုင်ခုံများ", 3),
        new("dining_amenity", null, "free_onsite_parking", "Free On-site Parking", "အခမဲ့ ယာဉ်ရပ်နားစခန်း", 4),
        new("dining_amenity", null, "wheelchair_accessible", "Wheelchair Accessible", "ဘီးတပ်ကုလားထိုင် သွားလာနိုင်မှု", 5),
        new("dining_amenity", null, "high_chairs_children", "High Chairs for Children", "ကလေးငယ်များ ထိုင်ရန် ထိုင်ခုံ", 6),
        new("dining_amenity", null, "live_music_cultural", "Live Music & Cultural Performance", "တေးဂီတနှင့် ယဉ်ကျေးမှု သရုပ်ဖော် တိုက်ရိုက် ဖျော်ဖြေခြင်း", 7),
        new("dining_amenity", null, "full_bar_wine_list", "Full Bar / Wine List", "အဖျော်ယမကာ အပြည့်အစုံ ရှိနိုင်သော ကောင်တာ / ဝိုင်စာရင်းများ", 8),

        // 12. Dining Reservation Policies (3 items - OTA: DIN)
        new("reservation_policy", null, "walk_ins_only", "Walk-ins Only", "ကြိုတင်မှာရန် မလို", 1),
        new("reservation_policy", null, "reservation_recommended", "Reservation Recommended", "ကြိုတင်မှာယူရန် အကြံပြုသည်", 2),
        new("reservation_policy", null, "reservation_required_large_groups", "Reservation Required for Large Groups", "လူဦးရေများပါက ကြိုတင်မှာရန် လိုအပ်သည်", 3),
    ];

    public static async Task SeedAsync(
        IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);

        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var clock = scope.ServiceProvider.GetRequiredService<IClock>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
            .CreateLogger(nameof(CatalogOptionSeeder));

        var now = clock.UtcNow;
        var pendingMigrations = await db.Database.GetPendingMigrationsAsync(cancellationToken);
        if (pendingMigrations.Any())
        {
            await db.Database.MigrateAsync(cancellationToken);
            logger.LogInformation("Applied pending EF Core migrations automatically.");
        }

        var existingKeys = (await db.CatalogOptions
            .Where(o => o.OrganizationId == null)
            .Select(o => new { o.Group, o.Code })
            .ToListAsync(cancellationToken))
            .Select(x => $"{x.Group}:{x.Code}")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var toInsert = DefaultOptions
            .Where(row => !existingKeys.Contains($"{row.Group}:{row.Code}"))
            .Select(row => new CatalogOption
            {
                Id = Guid.NewGuid(),
                Group = row.Group,
                SubGroup = row.SubGroup,
                Code = row.Code,
                NameEn = row.NameEn,
                NameMy = row.NameMy,
                OrganizationId = null,
                SortOrder = row.SortOrder,
                IsActive = true,
                CreatedAt = now
            })
            .ToArray();

        if (toInsert.Length > 0)
        {
            await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
            db.CatalogOptions.AddRange(toInsert);
            await db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            logger.LogInformation("Seeded {Count} default catalog options.", toInsert.Length);
        }
    }
}
