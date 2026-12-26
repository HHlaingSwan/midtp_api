using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Idtp.DBAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddMediaAndCoreCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "guide_profiles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    region_id = table.Column<Guid>(type: "uuid", nullable: true),
                    township_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    is_featured = table.Column<bool>(type: "boolean", nullable: false),
                    featured_order = table.Column<int>(type: "integer", nullable: true),
                    name_en = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    name_my = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    description_en = table.Column<string>(type: "text", nullable: true),
                    description_my = table.Column<string>(type: "text", nullable: true),
                    license_number = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    license_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    experience_years = table.Column<int>(type: "integer", nullable: true),
                    phone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    website = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    social_links_json = table.Column<string>(type: "jsonb", nullable: true),
                    languages = table.Column<string[]>(type: "text[]", nullable: false),
                    specialties = table.Column<string[]>(type: "text[]", nullable: false),
                    operating_region_ids = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    daily_rate = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    half_day_rate = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    service_packages_json = table.Column<string>(type: "jsonb", nullable: true),
                    cover_media_id = table.Column<Guid>(type: "uuid", nullable: true),
                    gallery_media_ids = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    review_note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    submitted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    published_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_guide_profiles", x => x.id);
                    table.ForeignKey(
                        name: "FK_guide_profiles_organizations_organization_id",
                        column: x => x.organization_id,
                        principalTable: "organizations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_guide_profiles_regions_region_id",
                        column: x => x.region_id,
                        principalTable: "regions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_guide_profiles_regions_township_id",
                        column: x => x.township_id,
                        principalTable: "regions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "media_files",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: true),
                    uploaded_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    category = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    is_external_link = table.Column<bool>(type: "boolean", nullable: false),
                    storage_path_or_url = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                    original_file_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    content_type = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    size_bytes = table.Column<long>(type: "bigint", nullable: false),
                    sha256_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    alt_text_en = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    alt_text_my = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_media_files", x => x.id);
                    table.ForeignKey(
                        name: "FK_media_files_organizations_organization_id",
                        column: x => x.organization_id,
                        principalTable: "organizations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_media_files_users_uploaded_by_user_id",
                        column: x => x.uploaded_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "properties",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    region_id = table.Column<Guid>(type: "uuid", nullable: true),
                    township_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    is_featured = table.Column<bool>(type: "boolean", nullable: false),
                    featured_order = table.Column<int>(type: "integer", nullable: true),
                    name_en = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    name_my = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    description_en = table.Column<string>(type: "text", nullable: true),
                    description_my = table.Column<string>(type: "text", nullable: true),
                    property_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    star_rating = table.Column<int>(type: "integer", nullable: true),
                    built_year = table.Column<short>(type: "smallint", nullable: true),
                    renovated_year = table.Column<short>(type: "smallint", nullable: true),
                    address_en = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    address_my = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    latitude = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                    longitude = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                    phone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    website = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    social_links_json = table.Column<string>(type: "jsonb", nullable: true),
                    check_in_time = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    check_out_time = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    amenities = table.Column<string[]>(type: "text[]", nullable: false),
                    accessibility_features = table.Column<string[]>(type: "text[]", nullable: false),
                    cancellation_policy = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    payment_methods = table.Column<string[]>(type: "text[]", nullable: false),
                    house_rules_en = table.Column<string>(type: "text", nullable: true),
                    house_rules_my = table.Column<string>(type: "text", nullable: true),
                    cover_media_id = table.Column<Guid>(type: "uuid", nullable: true),
                    gallery_media_ids = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    review_note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    submitted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    published_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_properties", x => x.id);
                    table.ForeignKey(
                        name: "FK_properties_organizations_organization_id",
                        column: x => x.organization_id,
                        principalTable: "organizations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_properties_regions_region_id",
                        column: x => x.region_id,
                        principalTable: "regions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_properties_regions_township_id",
                        column: x => x.township_id,
                        principalTable: "regions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "tour_operator_profiles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    region_id = table.Column<Guid>(type: "uuid", nullable: true),
                    township_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    is_featured = table.Column<bool>(type: "boolean", nullable: false),
                    featured_order = table.Column<int>(type: "integer", nullable: true),
                    name_en = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    name_my = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    description_en = table.Column<string>(type: "text", nullable: true),
                    description_my = table.Column<string>(type: "text", nullable: true),
                    license_number = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    address_en = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    address_my = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    latitude = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                    longitude = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                    phone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    website = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    social_links_json = table.Column<string>(type: "jsonb", nullable: true),
                    operating_region_ids = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    languages = table.Column<string[]>(type: "text[]", nullable: false),
                    specialties = table.Column<string[]>(type: "text[]", nullable: false),
                    cover_media_id = table.Column<Guid>(type: "uuid", nullable: true),
                    gallery_media_ids = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    review_note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    submitted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    published_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tour_operator_profiles", x => x.id);
                    table.ForeignKey(
                        name: "FK_tour_operator_profiles_organizations_organization_id",
                        column: x => x.organization_id,
                        principalTable: "organizations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tour_operator_profiles_regions_region_id",
                        column: x => x.region_id,
                        principalTable: "regions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_tour_operator_profiles_regions_township_id",
                        column: x => x.township_id,
                        principalTable: "regions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "room_types",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    property_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    name_en = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    name_my = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description_en = table.Column<string>(type: "text", nullable: true),
                    description_my = table.Column<string>(type: "text", nullable: true),
                    max_guests = table.Column<int>(type: "integer", nullable: false),
                    max_adults = table.Column<int>(type: "integer", nullable: false),
                    max_children = table.Column<int>(type: "integer", nullable: false),
                    total_rooms = table.Column<int>(type: "integer", nullable: false),
                    base_price = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    breakfast_included = table.Column<bool>(type: "boolean", nullable: false),
                    beds_json = table.Column<string>(type: "jsonb", nullable: true),
                    amenities = table.Column<string[]>(type: "text[]", nullable: false),
                    gallery_media_ids = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_room_types", x => x.id);
                    table.ForeignKey(
                        name: "FK_room_types_properties_property_id",
                        column: x => x.property_id,
                        principalTable: "properties",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "tour_packages",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    operator_profile_id = table.Column<Guid>(type: "uuid", nullable: true),
                    region_id = table.Column<Guid>(type: "uuid", nullable: true),
                    township_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    is_featured = table.Column<bool>(type: "boolean", nullable: false),
                    featured_order = table.Column<int>(type: "integer", nullable: true),
                    name_en = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    name_my = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    description_en = table.Column<string>(type: "text", nullable: true),
                    description_my = table.Column<string>(type: "text", nullable: true),
                    tour_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    duration_days = table.Column<int>(type: "integer", nullable: false),
                    duration_nights = table.Column<int>(type: "integer", nullable: false),
                    price_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    price_basis = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    min_pax = table.Column<int>(type: "integer", nullable: false),
                    max_pax = table.Column<int>(type: "integer", nullable: false),
                    destination_region_ids = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    itinerary_json = table.Column<string>(type: "jsonb", nullable: true),
                    inclusions = table.Column<string[]>(type: "text[]", nullable: false),
                    exclusions = table.Column<string[]>(type: "text[]", nullable: false),
                    cover_media_id = table.Column<Guid>(type: "uuid", nullable: true),
                    gallery_media_ids = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    review_note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    submitted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    published_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tour_packages", x => x.id);
                    table.ForeignKey(
                        name: "FK_tour_packages_organizations_organization_id",
                        column: x => x.organization_id,
                        principalTable: "organizations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tour_packages_regions_region_id",
                        column: x => x.region_id,
                        principalTable: "regions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_tour_packages_regions_township_id",
                        column: x => x.township_id,
                        principalTable: "regions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_tour_packages_tour_operator_profiles_operator_profile_id",
                        column: x => x.operator_profile_id,
                        principalTable: "tour_operator_profiles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_guide_profiles_organization_id",
                table: "guide_profiles",
                column: "organization_id");

            migrationBuilder.CreateIndex(
                name: "IX_guide_profiles_region_id",
                table: "guide_profiles",
                column: "region_id");

            migrationBuilder.CreateIndex(
                name: "IX_guide_profiles_status_is_featured_featured_order",
                table: "guide_profiles",
                columns: new[] { "status", "is_featured", "featured_order" });

            migrationBuilder.CreateIndex(
                name: "IX_guide_profiles_status_region_id",
                table: "guide_profiles",
                columns: new[] { "status", "region_id" });

            migrationBuilder.CreateIndex(
                name: "IX_guide_profiles_township_id",
                table: "guide_profiles",
                column: "township_id");

            migrationBuilder.CreateIndex(
                name: "IX_media_files_organization_id",
                table: "media_files",
                column: "organization_id");

            migrationBuilder.CreateIndex(
                name: "IX_media_files_uploaded_by_user_id",
                table: "media_files",
                column: "uploaded_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_properties_organization_id",
                table: "properties",
                column: "organization_id");

            migrationBuilder.CreateIndex(
                name: "IX_properties_region_id",
                table: "properties",
                column: "region_id");

            migrationBuilder.CreateIndex(
                name: "IX_properties_status_is_featured_featured_order",
                table: "properties",
                columns: new[] { "status", "is_featured", "featured_order" });

            migrationBuilder.CreateIndex(
                name: "IX_properties_status_region_id",
                table: "properties",
                columns: new[] { "status", "region_id" });

            migrationBuilder.CreateIndex(
                name: "IX_properties_township_id",
                table: "properties",
                column: "township_id");

            migrationBuilder.CreateIndex(
                name: "IX_room_types_property_id",
                table: "room_types",
                column: "property_id");

            migrationBuilder.CreateIndex(
                name: "IX_tour_operator_profiles_organization_id",
                table: "tour_operator_profiles",
                column: "organization_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tour_operator_profiles_region_id",
                table: "tour_operator_profiles",
                column: "region_id");

            migrationBuilder.CreateIndex(
                name: "IX_tour_operator_profiles_status_region_id",
                table: "tour_operator_profiles",
                columns: new[] { "status", "region_id" });

            migrationBuilder.CreateIndex(
                name: "IX_tour_operator_profiles_township_id",
                table: "tour_operator_profiles",
                column: "township_id");

            migrationBuilder.CreateIndex(
                name: "IX_tour_packages_operator_profile_id",
                table: "tour_packages",
                column: "operator_profile_id");

            migrationBuilder.CreateIndex(
                name: "IX_tour_packages_organization_id",
                table: "tour_packages",
                column: "organization_id");

            migrationBuilder.CreateIndex(
                name: "IX_tour_packages_region_id",
                table: "tour_packages",
                column: "region_id");

            migrationBuilder.CreateIndex(
                name: "IX_tour_packages_status_is_featured_featured_order",
                table: "tour_packages",
                columns: new[] { "status", "is_featured", "featured_order" });

            migrationBuilder.CreateIndex(
                name: "IX_tour_packages_status_region_id",
                table: "tour_packages",
                columns: new[] { "status", "region_id" });

            migrationBuilder.CreateIndex(
                name: "IX_tour_packages_township_id",
                table: "tour_packages",
                column: "township_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "guide_profiles");

            migrationBuilder.DropTable(
                name: "media_files");

            migrationBuilder.DropTable(
                name: "room_types");

            migrationBuilder.DropTable(
                name: "tour_packages");

            migrationBuilder.DropTable(
                name: "properties");

            migrationBuilder.DropTable(
                name: "tour_operator_profiles");
        }
    }
}
