using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Idtp.DBAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddUnifiedCatalogListingsView : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE OR REPLACE VIEW v_all_catalog_listings AS
                SELECT 'Accommodation'::text AS kind, 'Accommodation'::text AS category, id, organization_id, region_id, township_id, name_en, name_my, status, is_featured, published_at, created_at FROM properties
                UNION ALL
                SELECT 'TourOperator'::text, 'TourOperator'::text, id, organization_id, region_id, township_id, name_en, name_my, status, is_featured, published_at, created_at FROM tour_operator_profiles
                UNION ALL
                SELECT 'TourPackage'::text, 'TourOperator'::text, id, organization_id, region_id, township_id, name_en, name_my, status, is_featured, published_at, created_at FROM tour_packages
                UNION ALL
                SELECT 'TourGuide'::text, 'TourGuide'::text, id, organization_id, region_id, township_id, name_en, name_my, status, is_featured, published_at, created_at FROM guide_profiles
                UNION ALL
                SELECT 'Dining'::text, 'Dining'::text, id, organization_id, region_id, township_id, name_en, name_my, status, is_featured, published_at, created_at FROM dining_listings
                UNION ALL
                SELECT 'Wellness'::text, 'Wellness'::text, id, organization_id, region_id, township_id, name_en, name_my, status, is_featured, published_at, created_at FROM wellness_listings
                UNION ALL
                SELECT 'Nightlife'::text, 'Nightlife'::text, id, organization_id, region_id, township_id, name_en, name_my, status, is_featured, published_at, created_at FROM nightlife_listings
                UNION ALL
                SELECT 'GroundTransport'::text, 'GroundTransport'::text, id, organization_id, region_id, township_id, name_en, name_my, status, is_featured, published_at, created_at FROM ground_transport_listings
                UNION ALL
                SELECT 'Retail'::text, 'Retail'::text, id, organization_id, region_id, township_id, name_en, name_my, status, is_featured, published_at, created_at FROM retail_listings
                UNION ALL
                SELECT 'EventOrganizer'::text, 'EventOrganizer'::text, id, organization_id, region_id, township_id, name_en, name_my, status, is_featured, published_at, created_at FROM event_organizer_listings;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP VIEW IF EXISTS v_all_catalog_listings;");
        }
    }
}
