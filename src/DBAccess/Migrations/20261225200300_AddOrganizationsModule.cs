using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Idtp.DBAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddOrganizationsModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "organizations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    category = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    legal_name_en = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    legal_name_my = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    display_name_en = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    display_name_my = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    year_established = table.Column<short>(type: "smallint", nullable: true),
                    region_id = table.Column<Guid>(type: "uuid", nullable: true),
                    township_id = table.Column<Guid>(type: "uuid", nullable: true),
                    address_en = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    address_my = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    phone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    website = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    social_links_json = table.Column<string>(type: "jsonb", nullable: true),
                    logo_media_id = table.Column<Guid>(type: "uuid", nullable: true),
                    license_number = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    credentials_json = table.Column<string>(type: "jsonb", nullable: true),
                    manual_booking_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    booking_policy_json = table.Column<string>(type: "jsonb", nullable: true),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    approved_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    approved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organizations", x => x.id);
                    table.ForeignKey(
                        name: "FK_organizations_regions_region_id",
                        column: x => x.region_id,
                        principalTable: "regions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_organizations_regions_township_id",
                        column: x => x.township_id,
                        principalTable: "regions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "organization_members",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    invited_email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    role = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    permissions = table.Column<string[]>(type: "text[]", nullable: false),
                    status = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    invite_token_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    invite_expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_members", x => x.id);
                    table.ForeignKey(
                        name: "FK_organization_members_organizations_organization_id",
                        column: x => x.organization_id,
                        principalTable: "organizations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_organization_members_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_organization_members_invite_token_hash",
                table: "organization_members",
                column: "invite_token_hash",
                unique: true,
                filter: "invite_token_hash IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_organization_members_invited_email",
                table: "organization_members",
                column: "invited_email");

            migrationBuilder.CreateIndex(
                name: "IX_organization_members_organization_id_user_id",
                table: "organization_members",
                columns: new[] { "organization_id", "user_id" },
                unique: true,
                filter: "user_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_organization_members_user_id",
                table: "organization_members",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_organizations_category_status",
                table: "organizations",
                columns: new[] { "category", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_organizations_region_id",
                table: "organizations",
                column: "region_id");

            migrationBuilder.CreateIndex(
                name: "IX_organizations_township_id",
                table: "organizations",
                column: "township_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "organization_members");

            migrationBuilder.DropTable(
                name: "organizations");
        }
    }
}
