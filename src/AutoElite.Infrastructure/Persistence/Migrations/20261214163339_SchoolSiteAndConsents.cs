using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoElite.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Adds the profile of the school and the versions of its privacy policy for the public website, whether a course is
    /// offered there, and the consents of leads and users. The existing settings get the default name, and the existing
    /// courses stay on offer.
    /// </summary>
    public partial class SchoolSiteAndConsents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "consent_given_at_utc",
                table: "users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "consent_policy_version",
                table: "users",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "description",
                table: "school_settings",
                type: "character varying(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "email",
                table: "school_settings",
                type: "character varying(320)",
                maxLength: 320,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "name",
                table: "school_settings",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "AutoElite");

            migrationBuilder.AddColumn<string>(
                name: "phone",
                table: "school_settings",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "consent_given_at_utc",
                table: "leads",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "consent_policy_version",
                table: "leads",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_shown_on_site",
                table: "courses",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.CreateTable(
                name: "privacy_policies",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false),
                    text = table.Column<string>(type: "character varying(50000)", maxLength: 50000, nullable: false),
                    published_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    modified_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_privacy_policies", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_privacy_policies_version",
                table: "privacy_policies",
                column: "version",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "privacy_policies");

            migrationBuilder.DropColumn(
                name: "consent_given_at_utc",
                table: "users");

            migrationBuilder.DropColumn(
                name: "consent_policy_version",
                table: "users");

            migrationBuilder.DropColumn(
                name: "description",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "email",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "name",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "phone",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "consent_given_at_utc",
                table: "leads");

            migrationBuilder.DropColumn(
                name: "consent_policy_version",
                table: "leads");

            migrationBuilder.DropColumn(
                name: "is_shown_on_site",
                table: "courses");
        }
    }
}
