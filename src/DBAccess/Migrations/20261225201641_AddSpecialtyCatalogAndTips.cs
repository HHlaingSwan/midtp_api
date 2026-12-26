using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Idtp.DBAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddSpecialtyCatalogAndTips : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "dining_listings",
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
                    cuisine_types = table.Column<string[]>(type: "text[]", nullable: false),
                    meal_types = table.Column<string[]>(type: "text[]", nullable: false),
                    dietary_options = table.Column<string[]>(type: "text[]", nullable: false),
                    price_level = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    seating_capacity = table.Column<int>(type: "integer", nullable: true),
                    reservation_available = table.Column<bool>(type: "boolean", nullable: false),
                    opening_hours_json = table.Column<string>(type: "jsonb", nullable: true),
                    address_en = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    address_my = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    latitude = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                    longitude = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                    phone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    website = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_dining_listings", x => x.id);
                    table.ForeignKey(
                        name: "FK_dining_listings_organizations_organization_id",
                        column: x => x.organization_id,
                        principalTable: "organizations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_dining_listings_regions_region_id",
                        column: x => x.region_id,
                        principalTable: "regions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_dining_listings_regions_township_id",
                        column: x => x.township_id,
                        principalTable: "regions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "event_organizer_listings",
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
                    event_types = table.Column<string[]>(type: "text[]", nullable: false),
                    max_attendee_capacity = table.Column<int>(type: "integer", nullable: true),
                    service_region_ids = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    packages_json = table.Column<string>(type: "jsonb", nullable: true),
                    address_en = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    address_my = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    phone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    website = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_event_organizer_listings", x => x.id);
                    table.ForeignKey(
                        name: "FK_event_organizer_listings_organizations_organization_id",
                        column: x => x.organization_id,
                        principalTable: "organizations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_event_organizer_listings_regions_region_id",
                        column: x => x.region_id,
                        principalTable: "regions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_event_organizer_listings_regions_township_id",
                        column: x => x.township_id,
                        principalTable: "regions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "ground_transport_listings",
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
                    transport_types = table.Column<string[]>(type: "text[]", nullable: false),
                    with_driver_available = table.Column<bool>(type: "boolean", nullable: false),
                    self_drive_available = table.Column<bool>(type: "boolean", nullable: false),
                    service_region_ids = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    fleet_rates_json = table.Column<string>(type: "jsonb", nullable: true),
                    starting_daily_rate = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    address_en = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    address_my = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    phone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    website = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_ground_transport_listings", x => x.id);
                    table.ForeignKey(
                        name: "FK_ground_transport_listings_organizations_organization_id",
                        column: x => x.organization_id,
                        principalTable: "organizations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ground_transport_listings_regions_region_id",
                        column: x => x.region_id,
                        principalTable: "regions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ground_transport_listings_regions_township_id",
                        column: x => x.township_id,
                        principalTable: "regions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "nightlife_listings",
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
                    venue_type = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    highlights = table.Column<string[]>(type: "text[]", nullable: false),
                    min_age = table.Column<int>(type: "integer", nullable: true),
                    dress_code = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    opening_hours_json = table.Column<string>(type: "jsonb", nullable: true),
                    entry_fee = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    address_en = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    address_my = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    latitude = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                    longitude = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                    phone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    website = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_nightlife_listings", x => x.id);
                    table.ForeignKey(
                        name: "FK_nightlife_listings_organizations_organization_id",
                        column: x => x.organization_id,
                        principalTable: "organizations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_nightlife_listings_regions_region_id",
                        column: x => x.region_id,
                        principalTable: "regions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_nightlife_listings_regions_township_id",
                        column: x => x.township_id,
                        principalTable: "regions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "regional_tips",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    region_id = table.Column<Guid>(type: "uuid", nullable: false),
                    author_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    tip_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    title_en = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    title_my = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    content_en = table.Column<string>(type: "text", nullable: false),
                    content_my = table.Column<string>(type: "text", nullable: false),
                    cover_media_id = table.Column<Guid>(type: "uuid", nullable: true),
                    gallery_media_ids = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    published_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_regional_tips", x => x.id);
                    table.ForeignKey(
                        name: "FK_regional_tips_regions_region_id",
                        column: x => x.region_id,
                        principalTable: "regions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_regional_tips_users_author_user_id",
                        column: x => x.author_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "retail_listings",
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
                    product_categories = table.Column<string[]>(type: "text[]", nullable: false),
                    local_artisan_verified = table.Column<bool>(type: "boolean", nullable: false),
                    payment_methods = table.Column<string[]>(type: "text[]", nullable: false),
                    international_shipping = table.Column<bool>(type: "boolean", nullable: false),
                    opening_hours_json = table.Column<string>(type: "jsonb", nullable: true),
                    address_en = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    address_my = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    latitude = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                    longitude = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                    phone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    website = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_retail_listings", x => x.id);
                    table.ForeignKey(
                        name: "FK_retail_listings_organizations_organization_id",
                        column: x => x.organization_id,
                        principalTable: "organizations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_retail_listings_regions_region_id",
                        column: x => x.region_id,
                        principalTable: "regions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_retail_listings_regions_township_id",
                        column: x => x.township_id,
                        principalTable: "regions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "wellness_listings",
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
                    wellness_category = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    facilities = table.Column<string[]>(type: "text[]", nullable: false),
                    services_json = table.Column<string>(type: "jsonb", nullable: true),
                    opening_hours_json = table.Column<string>(type: "jsonb", nullable: true),
                    starting_price = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    address_en = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    address_my = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    latitude = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                    longitude = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                    phone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    website = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_wellness_listings", x => x.id);
                    table.ForeignKey(
                        name: "FK_wellness_listings_organizations_organization_id",
                        column: x => x.organization_id,
                        principalTable: "organizations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_wellness_listings_regions_region_id",
                        column: x => x.region_id,
                        principalTable: "regions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_wellness_listings_regions_township_id",
                        column: x => x.township_id,
                        principalTable: "regions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_dining_listings_organization_id",
                table: "dining_listings",
                column: "organization_id");

            migrationBuilder.CreateIndex(
                name: "IX_dining_listings_region_id",
                table: "dining_listings",
                column: "region_id");

            migrationBuilder.CreateIndex(
                name: "IX_dining_listings_status_region_id",
                table: "dining_listings",
                columns: new[] { "status", "region_id" });

            migrationBuilder.CreateIndex(
                name: "IX_dining_listings_township_id",
                table: "dining_listings",
                column: "township_id");

            migrationBuilder.CreateIndex(
                name: "IX_event_organizer_listings_organization_id",
                table: "event_organizer_listings",
                column: "organization_id");

            migrationBuilder.CreateIndex(
                name: "IX_event_organizer_listings_region_id",
                table: "event_organizer_listings",
                column: "region_id");

            migrationBuilder.CreateIndex(
                name: "IX_event_organizer_listings_status_region_id",
                table: "event_organizer_listings",
                columns: new[] { "status", "region_id" });

            migrationBuilder.CreateIndex(
                name: "IX_event_organizer_listings_township_id",
                table: "event_organizer_listings",
                column: "township_id");

            migrationBuilder.CreateIndex(
                name: "IX_ground_transport_listings_organization_id",
                table: "ground_transport_listings",
                column: "organization_id");

            migrationBuilder.CreateIndex(
                name: "IX_ground_transport_listings_region_id",
                table: "ground_transport_listings",
                column: "region_id");

            migrationBuilder.CreateIndex(
                name: "IX_ground_transport_listings_status_region_id",
                table: "ground_transport_listings",
                columns: new[] { "status", "region_id" });

            migrationBuilder.CreateIndex(
                name: "IX_ground_transport_listings_township_id",
                table: "ground_transport_listings",
                column: "township_id");

            migrationBuilder.CreateIndex(
                name: "IX_nightlife_listings_organization_id",
                table: "nightlife_listings",
                column: "organization_id");

            migrationBuilder.CreateIndex(
                name: "IX_nightlife_listings_region_id",
                table: "nightlife_listings",
                column: "region_id");

            migrationBuilder.CreateIndex(
                name: "IX_nightlife_listings_status_region_id",
                table: "nightlife_listings",
                columns: new[] { "status", "region_id" });

            migrationBuilder.CreateIndex(
                name: "IX_nightlife_listings_township_id",
                table: "nightlife_listings",
                column: "township_id");

            migrationBuilder.CreateIndex(
                name: "IX_regional_tips_author_user_id",
                table: "regional_tips",
                column: "author_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_regional_tips_region_id",
                table: "regional_tips",
                column: "region_id");

            migrationBuilder.CreateIndex(
                name: "IX_regional_tips_status_region_id_tip_type",
                table: "regional_tips",
                columns: new[] { "status", "region_id", "tip_type" });

            migrationBuilder.CreateIndex(
                name: "IX_retail_listings_organization_id",
                table: "retail_listings",
                column: "organization_id");

            migrationBuilder.CreateIndex(
                name: "IX_retail_listings_region_id",
                table: "retail_listings",
                column: "region_id");

            migrationBuilder.CreateIndex(
                name: "IX_retail_listings_status_region_id",
                table: "retail_listings",
                columns: new[] { "status", "region_id" });

            migrationBuilder.CreateIndex(
                name: "IX_retail_listings_township_id",
                table: "retail_listings",
                column: "township_id");

            migrationBuilder.CreateIndex(
                name: "IX_wellness_listings_organization_id",
                table: "wellness_listings",
                column: "organization_id");

            migrationBuilder.CreateIndex(
                name: "IX_wellness_listings_region_id",
                table: "wellness_listings",
                column: "region_id");

            migrationBuilder.CreateIndex(
                name: "IX_wellness_listings_status_region_id",
                table: "wellness_listings",
                columns: new[] { "status", "region_id" });

            migrationBuilder.CreateIndex(
                name: "IX_wellness_listings_township_id",
                table: "wellness_listings",
                column: "township_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "dining_listings");

            migrationBuilder.DropTable(
                name: "event_organizer_listings");

            migrationBuilder.DropTable(
                name: "ground_transport_listings");

            migrationBuilder.DropTable(
                name: "nightlife_listings");

            migrationBuilder.DropTable(
                name: "regional_tips");

            migrationBuilder.DropTable(
                name: "retail_listings");

            migrationBuilder.DropTable(
                name: "wellness_listings");
        }
    }
}
