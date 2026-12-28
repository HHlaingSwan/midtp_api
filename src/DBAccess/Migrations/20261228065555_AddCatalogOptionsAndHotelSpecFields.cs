using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Idtp.DBAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddCatalogOptionsAndHotelSpecFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "room_category",
                table: "room_types",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "business_registration_no",
                table: "properties",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "license_expiry_date",
                table: "properties",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "license_media_id",
                table: "properties",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "license_number",
                table: "properties",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "logo_media_id",
                table: "properties",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "short_teaser_en",
                table: "properties",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "short_teaser_my",
                table: "properties",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "catalog_options",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    option_group = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    sub_group = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name_en = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    name_my = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_catalog_options", x => x.id);
                    table.ForeignKey(
                        name: "FK_catalog_options_organizations_organization_id",
                        column: x => x.organization_id,
                        principalTable: "organizations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_catalog_options_option_group_code",
                table: "catalog_options",
                columns: new[] { "option_group", "code" },
                unique: true,
                filter: "organization_id IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_catalog_options_option_group_code_organization_id",
                table: "catalog_options",
                columns: new[] { "option_group", "code", "organization_id" },
                unique: true,
                filter: "organization_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_catalog_options_option_group_organization_id_is_active_sort~",
                table: "catalog_options",
                columns: new[] { "option_group", "organization_id", "is_active", "sort_order" });

            migrationBuilder.CreateIndex(
                name: "IX_catalog_options_organization_id",
                table: "catalog_options",
                column: "organization_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "catalog_options");

            migrationBuilder.DropColumn(
                name: "room_category",
                table: "room_types");

            migrationBuilder.DropColumn(
                name: "business_registration_no",
                table: "properties");

            migrationBuilder.DropColumn(
                name: "license_expiry_date",
                table: "properties");

            migrationBuilder.DropColumn(
                name: "license_media_id",
                table: "properties");

            migrationBuilder.DropColumn(
                name: "license_number",
                table: "properties");

            migrationBuilder.DropColumn(
                name: "logo_media_id",
                table: "properties");

            migrationBuilder.DropColumn(
                name: "short_teaser_en",
                table: "properties");

            migrationBuilder.DropColumn(
                name: "short_teaser_my",
                table: "properties");
        }
    }
}
