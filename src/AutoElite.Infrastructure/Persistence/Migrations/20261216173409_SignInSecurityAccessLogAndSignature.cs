using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoElite.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Adds the sign-in rules to the settings with the defaults a new school gets, so that a school that has settings
    /// already asks managers for a code and closes sign-in after five wrong passwords or codes for fifteen minutes;
    /// remembers the failed sign-ins and the code of an account; makes each refresh token carry its session, a token issued
    /// before being a session of its own; and adds the sign-in challenges, the devices users mark as their own, the access
    /// log to personal data, and the agreement on the electronic signature with its acceptances.
    /// </summary>
    public partial class SignInSecurityAccessLogAndSignature : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "last_failed_sign_in_address",
                table: "user_accounts",
                type: "character varying(45)",
                maxLength: 45,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "last_failed_sign_in_at_utc",
                table: "user_accounts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "two_factor_enabled_at_utc",
                table: "user_accounts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "two_factor_grace_sign_ins_used",
                table: "user_accounts",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "access_log_retention_years",
                table: "school_settings",
                type: "integer",
                nullable: false,
                defaultValue: 3);

            migrationBuilder.AddColumn<TimeSpan>(
                name: "lockout_duration",
                table: "school_settings",
                type: "interval",
                nullable: false,
                defaultValue: TimeSpan.FromMinutes(15));

            migrationBuilder.AddColumn<int>(
                name: "max_failed_sign_ins",
                table: "school_settings",
                type: "integer",
                nullable: false,
                defaultValue: 5);

            migrationBuilder.AddColumn<TimeSpan>(
                name: "session_idle_lifetime",
                table: "school_settings",
                type: "interval",
                nullable: false,
                defaultValue: TimeSpan.FromDays(30));

            migrationBuilder.AddColumn<TimeSpan>(
                name: "trusted_device_lifetime",
                table: "school_settings",
                type: "interval",
                nullable: false,
                defaultValue: TimeSpan.FromDays(30));

            migrationBuilder.AddColumn<int>(
                name: "two_factor_grace_sign_ins",
                table: "school_settings",
                type: "integer",
                nullable: false,
                defaultValue: 3);

            migrationBuilder.AddColumn<string[]>(
                name: "two_factor_roles",
                table: "school_settings",
                type: "text[]",
                nullable: false,
                defaultValue: new[] { "Manager" });

            migrationBuilder.AddColumn<string>(
                name: "address",
                table: "refresh_tokens",
                type: "character varying(45)",
                maxLength: 45,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "device_name",
                table: "refresh_tokens",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "session_id",
                table: "refresh_tokens",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<DateTime>(
                name: "session_started_at_utc",
                table: "refresh_tokens",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            // A refresh token issued before sessions were kept is a session of its own, started when it was issued.
            migrationBuilder.Sql("UPDATE refresh_tokens SET session_id = id, session_started_at_utc = created_at_utc;");

            migrationBuilder.CreateTable(
                name: "access_log",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    action = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    record_id = table.Column<Guid>(type: "uuid", nullable: true),
                    subject_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    subject_lead_id = table.Column<Guid>(type: "uuid", nullable: true),
                    details = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    address = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                    device_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_access_log", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "sign_in_challenges",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    expires_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    closed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sign_in_challenges", x => x.id);
                    table.ForeignKey(
                        name: "fk_sign_in_challenges_user_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "signature_agreements",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    edition = table.Column<int>(type: "integer", nullable: false),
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
                    table.PrimaryKey("pk_signature_agreements", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "trusted_devices",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    device_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    expires_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    revoked_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_trusted_devices", x => x.id);
                    table.ForeignKey(
                        name: "fk_trusted_devices_user_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "signature_agreement_acceptances",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    agreement_id = table.Column<Guid>(type: "uuid", nullable: false),
                    edition = table.Column<int>(type: "integer", nullable: false),
                    accepted_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    address = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                    device_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_signature_agreement_acceptances", x => x.id);
                    table.ForeignKey(
                        name: "fk_signature_agreement_acceptances_signature_agreement_agreeme",
                        column: x => x.agreement_id,
                        principalTable: "signature_agreements",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_signature_agreement_acceptances_user_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_refresh_tokens_session_id",
                table: "refresh_tokens",
                column: "session_id");

            migrationBuilder.CreateIndex(
                name: "ix_access_log_at_utc",
                table: "access_log",
                column: "at_utc");

            migrationBuilder.CreateIndex(
                name: "ix_access_log_subject_user_id_at_utc",
                table: "access_log",
                columns: new[] { "subject_user_id", "at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_access_log_user_id_at_utc",
                table: "access_log",
                columns: new[] { "user_id", "at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_sign_in_challenges_token_hash",
                table: "sign_in_challenges",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_sign_in_challenges_user_id",
                table: "sign_in_challenges",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_signature_agreement_acceptances_agreement_id",
                table: "signature_agreement_acceptances",
                column: "agreement_id");

            migrationBuilder.CreateIndex(
                name: "ix_signature_agreement_acceptances_user_id_agreement_id",
                table: "signature_agreement_acceptances",
                columns: new[] { "user_id", "agreement_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_signature_agreements_edition",
                table: "signature_agreements",
                column: "edition",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_trusted_devices_token_hash",
                table: "trusted_devices",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_trusted_devices_user_id",
                table: "trusted_devices",
                column: "user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "access_log");

            migrationBuilder.DropTable(
                name: "sign_in_challenges");

            migrationBuilder.DropTable(
                name: "signature_agreement_acceptances");

            migrationBuilder.DropTable(
                name: "trusted_devices");

            migrationBuilder.DropTable(
                name: "signature_agreements");

            migrationBuilder.DropIndex(
                name: "ix_refresh_tokens_session_id",
                table: "refresh_tokens");

            migrationBuilder.DropColumn(
                name: "last_failed_sign_in_address",
                table: "user_accounts");

            migrationBuilder.DropColumn(
                name: "last_failed_sign_in_at_utc",
                table: "user_accounts");

            migrationBuilder.DropColumn(
                name: "two_factor_enabled_at_utc",
                table: "user_accounts");

            migrationBuilder.DropColumn(
                name: "two_factor_grace_sign_ins_used",
                table: "user_accounts");

            migrationBuilder.DropColumn(
                name: "access_log_retention_years",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "lockout_duration",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "max_failed_sign_ins",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "session_idle_lifetime",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "trusted_device_lifetime",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "two_factor_grace_sign_ins",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "two_factor_roles",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "address",
                table: "refresh_tokens");

            migrationBuilder.DropColumn(
                name: "device_name",
                table: "refresh_tokens");

            migrationBuilder.DropColumn(
                name: "session_id",
                table: "refresh_tokens");

            migrationBuilder.DropColumn(
                name: "session_started_at_utc",
                table: "refresh_tokens");
        }
    }
}
