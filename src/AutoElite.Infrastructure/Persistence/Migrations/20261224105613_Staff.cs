using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoElite.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Staff : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "counts_pay",
                table: "school_settings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "expired_licence_closes_windows",
                table: "school_settings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string[]>(
                name: "roles_with_papers",
                table: "school_settings",
                type: "text[]",
                nullable: false,
                defaultValue: new string[0]);

            migrationBuilder.AddColumn<int[]>(
                name: "staff_paper_reminder_days",
                table: "school_settings",
                type: "integer[]",
                nullable: false,
                defaultValue: new int[0]);

            migrationBuilder.AddColumn<bool>(
                name: "staff_see_hours",
                table: "school_settings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "staff_see_pay",
                table: "school_settings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "vacation_needs_approval",
                table: "school_settings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("""
                UPDATE school_settings
                SET counts_pay = TRUE,
                    expired_licence_closes_windows = TRUE,
                    roles_with_papers = ARRAY['TheoryInstructor', 'DrivingInstructor'],
                    staff_paper_reminder_days = ARRAY[30, 7, 1],
                    staff_see_hours = TRUE,
                    staff_see_pay = TRUE,
                    vacation_needs_approval = TRUE;
                """);

            // The kinds of papers become a list of the school; their identifiers are fixed, see BuiltInListItems.
            migrationBuilder.Sql("""
                INSERT INTO list_items (id, list, code, sort_order, is_system, is_hidden, created_at_utc)
                VALUES
                    ('0193c0de-0006-7000-8000-000000000001', 'StaffPapers', 'DrivingLicence', 1, TRUE, FALSE, now()),
                    ('0193c0de-0006-7000-8000-000000000002', 'StaffPapers', 'MedicalCertificate', 2, FALSE, FALSE, now()),
                    ('0193c0de-0006-7000-8000-000000000003', 'StaffPapers', 'InstructorCertificate', 3, FALSE, FALSE, now()),
                    ('0193c0de-0006-7000-8000-000000000004', 'StaffPapers', 'Other', 4, FALSE, FALSE, now());
                """);

            migrationBuilder.CreateTable(
                name: "staff_absences",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    from = table.Column<DateOnly>(type: "date", nullable: false),
                    until = table.Column<DateOnly>(type: "date", nullable: false),
                    comment = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    stand_in_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    requested_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    decided_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    decided_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    decision_note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    modified_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_staff_absences", x => x.id);
                    table.ForeignKey(
                        name: "fk_staff_absences_user_decided_by_user_id",
                        column: x => x.decided_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_staff_absences_user_requested_by_user_id",
                        column: x => x.requested_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_staff_absences_user_stand_in_id",
                        column: x => x.stand_in_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_staff_absences_user_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "staff_papers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    modified_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    kind_id = table.Column<Guid>(type: "uuid", nullable: false),
                    number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    valid_from = table.Column<DateOnly>(type: "date", nullable: true),
                    valid_until = table.Column<DateOnly>(type: "date", nullable: true),
                    note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    reminded_days_before = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_staff_papers", x => x.id);
                    table.ForeignKey(
                        name: "fk_staff_papers_list_items_kind_id",
                        column: x => x.kind_id,
                        principalTable: "list_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_staff_papers_user_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_staff_absences_decided_by_user_id",
                table: "staff_absences",
                column: "decided_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_staff_absences_requested_by_user_id",
                table: "staff_absences",
                column: "requested_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_staff_absences_stand_in_id",
                table: "staff_absences",
                column: "stand_in_id");

            migrationBuilder.CreateIndex(
                name: "ix_staff_absences_status",
                table: "staff_absences",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_staff_absences_user_id_until",
                table: "staff_absences",
                columns: new[] { "user_id", "until" });

            migrationBuilder.CreateIndex(
                name: "ix_staff_papers_kind_id",
                table: "staff_papers",
                column: "kind_id");

            migrationBuilder.CreateIndex(
                name: "ix_staff_papers_user_id_kind_id",
                table: "staff_papers",
                columns: new[] { "user_id", "kind_id" });

            migrationBuilder.CreateIndex(
                name: "ix_staff_papers_valid_until",
                table: "staff_papers",
                column: "valid_until");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "staff_absences");

            migrationBuilder.DropTable(
                name: "staff_papers");

            migrationBuilder.Sql("DELETE FROM list_items WHERE list = 'StaffPapers';");

            migrationBuilder.DropColumn(
                name: "counts_pay",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "expired_licence_closes_windows",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "roles_with_papers",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "staff_paper_reminder_days",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "staff_see_hours",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "staff_see_pay",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "vacation_needs_approval",
                table: "school_settings");
        }
    }
}
