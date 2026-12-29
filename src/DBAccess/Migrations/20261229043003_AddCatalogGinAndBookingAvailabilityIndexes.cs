using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Idtp.DBAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddCatalogGinAndBookingAvailabilityIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_tour_packages_destination_region_ids",
                table: "tour_packages",
                column: "destination_region_ids")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "IX_tour_packages_gallery_media_ids",
                table: "tour_packages",
                column: "gallery_media_ids")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "IX_tour_operator_profiles_gallery_media_ids",
                table: "tour_operator_profiles",
                column: "gallery_media_ids")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "IX_tour_operator_profiles_operating_region_ids",
                table: "tour_operator_profiles",
                column: "operating_region_ids")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "IX_tour_operator_profiles_status_is_featured_featured_order",
                table: "tour_operator_profiles",
                columns: new[] { "status", "is_featured", "featured_order" });

            migrationBuilder.CreateIndex(
                name: "IX_room_types_gallery_media_ids",
                table: "room_types",
                column: "gallery_media_ids")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "IX_properties_amenities",
                table: "properties",
                column: "amenities")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "IX_properties_gallery_media_ids",
                table: "properties",
                column: "gallery_media_ids")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "IX_guide_profiles_gallery_media_ids",
                table: "guide_profiles",
                column: "gallery_media_ids")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "IX_guide_profiles_languages",
                table: "guide_profiles",
                column: "languages")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "IX_guide_profiles_operating_region_ids",
                table: "guide_profiles",
                column: "operating_region_ids")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "IX_bookings_target_id_room_type_id_status_start_date_end_date",
                table: "bookings",
                columns: new[] { "target_id", "room_type_id", "status", "start_date", "end_date" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_tour_packages_destination_region_ids",
                table: "tour_packages");

            migrationBuilder.DropIndex(
                name: "IX_tour_packages_gallery_media_ids",
                table: "tour_packages");

            migrationBuilder.DropIndex(
                name: "IX_tour_operator_profiles_gallery_media_ids",
                table: "tour_operator_profiles");

            migrationBuilder.DropIndex(
                name: "IX_tour_operator_profiles_operating_region_ids",
                table: "tour_operator_profiles");

            migrationBuilder.DropIndex(
                name: "IX_tour_operator_profiles_status_is_featured_featured_order",
                table: "tour_operator_profiles");

            migrationBuilder.DropIndex(
                name: "IX_room_types_gallery_media_ids",
                table: "room_types");

            migrationBuilder.DropIndex(
                name: "IX_properties_amenities",
                table: "properties");

            migrationBuilder.DropIndex(
                name: "IX_properties_gallery_media_ids",
                table: "properties");

            migrationBuilder.DropIndex(
                name: "IX_guide_profiles_gallery_media_ids",
                table: "guide_profiles");

            migrationBuilder.DropIndex(
                name: "IX_guide_profiles_languages",
                table: "guide_profiles");

            migrationBuilder.DropIndex(
                name: "IX_guide_profiles_operating_region_ids",
                table: "guide_profiles");

            migrationBuilder.DropIndex(
                name: "IX_bookings_target_id_room_type_id_status_start_date_end_date",
                table: "bookings");
        }
    }
}
