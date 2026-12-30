using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Idtp.DBAccess.Migrations
{
    /// <inheritdoc />
    public partial class ExpandDiningListingOnboarding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string[]>(
                name: "amenities",
                table: "dining_listings",
                type: "text[]",
                nullable: false,
                defaultValue: new string[0]);

            migrationBuilder.AddColumn<Guid[]>(
                name: "dish_media_ids",
                table: "dining_listings",
                type: "uuid[]",
                nullable: false,
                defaultValue: new Guid[0]);

            migrationBuilder.AddColumn<string>(
                name: "establishment_category",
                table: "dining_listings",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "has_private_dining_rooms",
                table: "dining_listings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid[]>(
                name: "interior_media_ids",
                table: "dining_listings",
                type: "uuid[]",
                nullable: false,
                defaultValue: new Guid[0]);

            migrationBuilder.AddColumn<DateOnly>(
                name: "license_expiry_date",
                table: "dining_listings",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "license_media_id",
                table: "dining_listings",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "license_number",
                table: "dining_listings",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "logo_media_id",
                table: "dining_listings",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid[]>(
                name: "menu_media_ids",
                table: "dining_listings",
                type: "uuid[]",
                nullable: false,
                defaultValue: new Guid[0]);

            migrationBuilder.AddColumn<string[]>(
                name: "payment_methods",
                table: "dining_listings",
                type: "text[]",
                nullable: false,
                defaultValue: new string[0]);

            migrationBuilder.AddColumn<int>(
                name: "private_dining_room_count",
                table: "dining_listings",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "reservation_policy",
                table: "dining_listings",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "short_teaser_en",
                table: "dining_listings",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "short_teaser_my",
                table: "dining_listings",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_dining_listings_amenities",
                table: "dining_listings",
                column: "amenities")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "IX_dining_listings_cuisine_types",
                table: "dining_listings",
                column: "cuisine_types")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "IX_dining_listings_dish_media_ids",
                table: "dining_listings",
                column: "dish_media_ids")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "IX_dining_listings_gallery_media_ids",
                table: "dining_listings",
                column: "gallery_media_ids")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "IX_dining_listings_interior_media_ids",
                table: "dining_listings",
                column: "interior_media_ids")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "IX_dining_listings_menu_media_ids",
                table: "dining_listings",
                column: "menu_media_ids")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "IX_dining_listings_status_is_featured_featured_order",
                table: "dining_listings",
                columns: new[] { "status", "is_featured", "featured_order" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_dining_listings_amenities",
                table: "dining_listings");

            migrationBuilder.DropIndex(
                name: "IX_dining_listings_cuisine_types",
                table: "dining_listings");

            migrationBuilder.DropIndex(
                name: "IX_dining_listings_dish_media_ids",
                table: "dining_listings");

            migrationBuilder.DropIndex(
                name: "IX_dining_listings_gallery_media_ids",
                table: "dining_listings");

            migrationBuilder.DropIndex(
                name: "IX_dining_listings_interior_media_ids",
                table: "dining_listings");

            migrationBuilder.DropIndex(
                name: "IX_dining_listings_menu_media_ids",
                table: "dining_listings");

            migrationBuilder.DropIndex(
                name: "IX_dining_listings_status_is_featured_featured_order",
                table: "dining_listings");

            migrationBuilder.DropColumn(
                name: "amenities",
                table: "dining_listings");

            migrationBuilder.DropColumn(
                name: "dish_media_ids",
                table: "dining_listings");

            migrationBuilder.DropColumn(
                name: "establishment_category",
                table: "dining_listings");

            migrationBuilder.DropColumn(
                name: "has_private_dining_rooms",
                table: "dining_listings");

            migrationBuilder.DropColumn(
                name: "interior_media_ids",
                table: "dining_listings");

            migrationBuilder.DropColumn(
                name: "license_expiry_date",
                table: "dining_listings");

            migrationBuilder.DropColumn(
                name: "license_media_id",
                table: "dining_listings");

            migrationBuilder.DropColumn(
                name: "license_number",
                table: "dining_listings");

            migrationBuilder.DropColumn(
                name: "logo_media_id",
                table: "dining_listings");

            migrationBuilder.DropColumn(
                name: "menu_media_ids",
                table: "dining_listings");

            migrationBuilder.DropColumn(
                name: "payment_methods",
                table: "dining_listings");

            migrationBuilder.DropColumn(
                name: "private_dining_room_count",
                table: "dining_listings");

            migrationBuilder.DropColumn(
                name: "reservation_policy",
                table: "dining_listings");

            migrationBuilder.DropColumn(
                name: "short_teaser_en",
                table: "dining_listings");

            migrationBuilder.DropColumn(
                name: "short_teaser_my",
                table: "dining_listings");
        }
    }
}
