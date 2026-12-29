using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Idtp.DBAccess.Migrations
{
    /// <inheritdoc />
    public partial class ExpandTourCompanyAndGuideProfiles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string[]>(
                name: "available_languages",
                table: "tour_packages",
                type: "text[]",
                nullable: false,
                defaultValue: new string[0]);

            migrationBuilder.AddColumn<string>(
                name: "departure_type",
                table: "tour_packages",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "package_code",
                table: "tour_packages",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "promo_video_url",
                table: "tour_packages",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string[]>(
                name: "association_memberships",
                table: "tour_operator_profiles",
                type: "text[]",
                nullable: false,
                defaultValue: new string[0]);

            migrationBuilder.AddColumn<string>(
                name: "cancellation_policy",
                table: "tour_operator_profiles",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<short>(
                name: "deposit_percentage",
                table: "tour_operator_profiles",
                type: "smallint",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "dica_expiry_date",
                table: "tour_operator_profiles",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "dica_license_media_id",
                table: "tour_operator_profiles",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "dica_registration_number",
                table: "tour_operator_profiles",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "has_public_liability_insurance",
                table: "tour_operator_profiles",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "has_travel_accident_insurance",
                table: "tour_operator_profiles",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateOnly>(
                name: "license_expiry_date",
                table: "tour_operator_profiles",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "logo_media_id",
                table: "tour_operator_profiles",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ministry_license_media_id",
                table: "tour_operator_profiles",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string[]>(
                name: "operator_categories",
                table: "tour_operator_profiles",
                type: "text[]",
                nullable: false,
                defaultValue: new string[0]);

            migrationBuilder.AddColumn<string>(
                name: "other_associations",
                table: "tour_operator_profiles",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "overview_en",
                table: "tour_operator_profiles",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "overview_my",
                table: "tour_operator_profiles",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string[]>(
                name: "payment_methods",
                table: "tour_operator_profiles",
                type: "text[]",
                nullable: false,
                defaultValue: new string[0]);

            migrationBuilder.AddColumn<string>(
                name: "promo_video_url",
                table: "tour_operator_profiles",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "regional_license_media_id",
                table: "tour_operator_profiles",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "registered_name_en",
                table: "tour_operator_profiles",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "registered_name_my",
                table: "tour_operator_profiles",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<string[]>(
                name: "service_offerings",
                table: "tour_operator_profiles",
                type: "text[]",
                nullable: false,
                defaultValue: new string[0]);

            migrationBuilder.AddColumn<string>(
                name: "support_email",
                table: "tour_operator_profiles",
                type: "character varying(254)",
                maxLength: 254,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "umta_license_media_id",
                table: "tour_operator_profiles",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "umta_member_card_media_id",
                table: "tour_operator_profiles",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<short>(
                name: "year_established",
                table: "tour_operator_profiles",
                type: "smallint",
                nullable: true);

            migrationBuilder.AddColumn<string[]>(
                name: "accepted_group_types",
                table: "guide_profiles",
                type: "text[]",
                nullable: false,
                defaultValue: new string[0]);

            migrationBuilder.AddColumn<string[]>(
                name: "association_memberships",
                table: "guide_profiles",
                type: "text[]",
                nullable: false,
                defaultValue: new string[0]);

            migrationBuilder.AddColumn<string>(
                name: "display_name",
                table: "guide_profiles",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string[]>(
                name: "fee_inclusions",
                table: "guide_profiles",
                type: "text[]",
                nullable: false,
                defaultValue: new string[0]);

            migrationBuilder.AddColumn<bool>(
                name: "first_aid_certified",
                table: "guide_profiles",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "first_aid_expiry_month",
                table: "guide_profiles",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "first_aid_issuer",
                table: "guide_profiles",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<short>(
                name: "full_day_max_hours",
                table: "guide_profiles",
                type: "smallint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "gender",
                table: "guide_profiles",
                type: "character varying(24)",
                maxLength: 24,
                nullable: true);

            migrationBuilder.AddColumn<short>(
                name: "half_day_max_hours",
                table: "guide_profiles",
                type: "smallint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "intro_video_url",
                table: "guide_profiles",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "language_proficiencies_json",
                table: "guide_profiles",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "license_expiry_date",
                table: "guide_profiles",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "license_media_id",
                table: "guide_profiles",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "other_languages",
                table: "guide_profiles",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "overtime_hourly_rate",
                table: "guide_profiles",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string[]>(
                name: "payment_methods",
                table: "guide_profiles",
                type: "text[]",
                nullable: false,
                defaultValue: new string[0]);

            migrationBuilder.AddColumn<string>(
                name: "short_bio_en",
                table: "guide_profiles",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "short_bio_my",
                table: "guide_profiles",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "available_languages",
                table: "tour_packages");

            migrationBuilder.DropColumn(
                name: "departure_type",
                table: "tour_packages");

            migrationBuilder.DropColumn(
                name: "package_code",
                table: "tour_packages");

            migrationBuilder.DropColumn(
                name: "promo_video_url",
                table: "tour_packages");

            migrationBuilder.DropColumn(
                name: "association_memberships",
                table: "tour_operator_profiles");

            migrationBuilder.DropColumn(
                name: "cancellation_policy",
                table: "tour_operator_profiles");

            migrationBuilder.DropColumn(
                name: "deposit_percentage",
                table: "tour_operator_profiles");

            migrationBuilder.DropColumn(
                name: "dica_expiry_date",
                table: "tour_operator_profiles");

            migrationBuilder.DropColumn(
                name: "dica_license_media_id",
                table: "tour_operator_profiles");

            migrationBuilder.DropColumn(
                name: "dica_registration_number",
                table: "tour_operator_profiles");

            migrationBuilder.DropColumn(
                name: "has_public_liability_insurance",
                table: "tour_operator_profiles");

            migrationBuilder.DropColumn(
                name: "has_travel_accident_insurance",
                table: "tour_operator_profiles");

            migrationBuilder.DropColumn(
                name: "license_expiry_date",
                table: "tour_operator_profiles");

            migrationBuilder.DropColumn(
                name: "logo_media_id",
                table: "tour_operator_profiles");

            migrationBuilder.DropColumn(
                name: "ministry_license_media_id",
                table: "tour_operator_profiles");

            migrationBuilder.DropColumn(
                name: "operator_categories",
                table: "tour_operator_profiles");

            migrationBuilder.DropColumn(
                name: "other_associations",
                table: "tour_operator_profiles");

            migrationBuilder.DropColumn(
                name: "overview_en",
                table: "tour_operator_profiles");

            migrationBuilder.DropColumn(
                name: "overview_my",
                table: "tour_operator_profiles");

            migrationBuilder.DropColumn(
                name: "payment_methods",
                table: "tour_operator_profiles");

            migrationBuilder.DropColumn(
                name: "promo_video_url",
                table: "tour_operator_profiles");

            migrationBuilder.DropColumn(
                name: "regional_license_media_id",
                table: "tour_operator_profiles");

            migrationBuilder.DropColumn(
                name: "registered_name_en",
                table: "tour_operator_profiles");

            migrationBuilder.DropColumn(
                name: "registered_name_my",
                table: "tour_operator_profiles");

            migrationBuilder.DropColumn(
                name: "service_offerings",
                table: "tour_operator_profiles");

            migrationBuilder.DropColumn(
                name: "support_email",
                table: "tour_operator_profiles");

            migrationBuilder.DropColumn(
                name: "umta_license_media_id",
                table: "tour_operator_profiles");

            migrationBuilder.DropColumn(
                name: "umta_member_card_media_id",
                table: "tour_operator_profiles");

            migrationBuilder.DropColumn(
                name: "year_established",
                table: "tour_operator_profiles");

            migrationBuilder.DropColumn(
                name: "accepted_group_types",
                table: "guide_profiles");

            migrationBuilder.DropColumn(
                name: "association_memberships",
                table: "guide_profiles");

            migrationBuilder.DropColumn(
                name: "display_name",
                table: "guide_profiles");

            migrationBuilder.DropColumn(
                name: "fee_inclusions",
                table: "guide_profiles");

            migrationBuilder.DropColumn(
                name: "first_aid_certified",
                table: "guide_profiles");

            migrationBuilder.DropColumn(
                name: "first_aid_expiry_month",
                table: "guide_profiles");

            migrationBuilder.DropColumn(
                name: "first_aid_issuer",
                table: "guide_profiles");

            migrationBuilder.DropColumn(
                name: "full_day_max_hours",
                table: "guide_profiles");

            migrationBuilder.DropColumn(
                name: "gender",
                table: "guide_profiles");

            migrationBuilder.DropColumn(
                name: "half_day_max_hours",
                table: "guide_profiles");

            migrationBuilder.DropColumn(
                name: "intro_video_url",
                table: "guide_profiles");

            migrationBuilder.DropColumn(
                name: "language_proficiencies_json",
                table: "guide_profiles");

            migrationBuilder.DropColumn(
                name: "license_expiry_date",
                table: "guide_profiles");

            migrationBuilder.DropColumn(
                name: "license_media_id",
                table: "guide_profiles");

            migrationBuilder.DropColumn(
                name: "other_languages",
                table: "guide_profiles");

            migrationBuilder.DropColumn(
                name: "overtime_hourly_rate",
                table: "guide_profiles");

            migrationBuilder.DropColumn(
                name: "payment_methods",
                table: "guide_profiles");

            migrationBuilder.DropColumn(
                name: "short_bio_en",
                table: "guide_profiles");

            migrationBuilder.DropColumn(
                name: "short_bio_my",
                table: "guide_profiles");
        }
    }
}
