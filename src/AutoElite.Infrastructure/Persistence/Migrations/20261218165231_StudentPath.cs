using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoElite.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class StudentPath : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "medical_certificate_categories",
                table: "users",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "medical_certificate_document_id",
                table: "users",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "medical_certificate_issued_on",
                table: "users",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "medical_certificate_number",
                table: "users",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "medical_certificate_reminded_on",
                table: "users",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "medical_certificate_valid_until",
                table: "users",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "admission_requires_medical_certificate",
                table: "school_settings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "admission_requires_no_debt",
                table: "school_settings",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "admission_requires_practice_hours",
                table: "school_settings",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "admission_requires_tests",
                table: "school_settings",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "admission_requires_theory",
                table: "school_settings",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "admission_test_count",
                table: "school_settings",
                type: "integer",
                nullable: false,
                defaultValue: 3);

            migrationBuilder.AddColumn<int>(
                name: "admission_theory_percent",
                table: "school_settings",
                type: "integer",
                nullable: false,
                defaultValue: 100);

            migrationBuilder.AddColumn<string>(
                name: "contract_completion",
                table: "school_settings",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "OnCertificate");

            migrationBuilder.AddColumn<Guid>(
                name: "exam_retake_service_id",
                table: "school_settings",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "free_exam_retakes",
                table: "school_settings",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "medical_certificate_reminder_days",
                table: "school_settings",
                type: "integer",
                nullable: false,
                defaultValue: 30);

            migrationBuilder.AddColumn<string>(
                name: "not_admitted_policy",
                table: "school_settings",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "Block");

            migrationBuilder.AddColumn<int>(
                name: "state_exam_long_retake_after_failures",
                table: "school_settings",
                type: "integer",
                nullable: false,
                defaultValue: 3);

            migrationBuilder.AddColumn<int>(
                name: "state_exam_long_retake_months",
                table: "school_settings",
                type: "integer",
                nullable: false,
                defaultValue: 6);

            migrationBuilder.AddColumn<int>(
                name: "state_exam_retake_days",
                table: "school_settings",
                type: "integer",
                nullable: false,
                defaultValue: 7);

            migrationBuilder.AddColumn<int>(
                name: "state_exam_theory_valid_months",
                table: "school_settings",
                type: "integer",
                nullable: false,
                defaultValue: 6);

            migrationBuilder.AddColumn<bool>(
                name: "students_may_report_state_exam",
                table: "school_settings",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "admitted_on",
                table: "contracts",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "certificate_issued_by",
                table: "contracts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "certificate_issued_on",
                table: "contracts",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "certificate_number",
                table: "contracts",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "manual_admission_reason",
                table: "contracts",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "manually_admitted_at_utc",
                table: "contracts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "manually_admitted_by",
                table: "contracts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "stage",
                table: "contracts",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "Learning");

            // Terminated contracts are at their own stage; the others are worked out by the job that refreshes stages.
            migrationBuilder.Sql("UPDATE contracts SET stage = 'Terminated' WHERE status = 'Terminated';");

            migrationBuilder.CreateTable(
                name: "state_exam_attempts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    contract_id = table.Column<Guid>(type: "uuid", nullable: false),
                    student_id = table.Column<Guid>(type: "uuid", nullable: false),
                    part = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    outcome = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    taken_on = table.Column<DateOnly>(type: "date", nullable: false),
                    taken_at = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    score = table.Column<int>(type: "integer", nullable: true),
                    office = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    reported_by_student = table.Column<bool>(type: "boolean", nullable: false),
                    recorded_by = table.Column<Guid>(type: "uuid", nullable: false),
                    confirmed_by = table.Column<Guid>(type: "uuid", nullable: true),
                    confirmed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    modified_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_state_exam_attempts", x => x.id);
                    table.ForeignKey(
                        name: "fk_state_exam_attempts_contracts_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_state_exam_attempts_user_confirmed_by",
                        column: x => x.confirmed_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_state_exam_attempts_user_recorded_by",
                        column: x => x.recorded_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_state_exam_attempts_user_student_id",
                        column: x => x.student_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_school_settings_exam_retake_service_id",
                table: "school_settings",
                column: "exam_retake_service_id");

            migrationBuilder.CreateIndex(
                name: "ix_contracts_certificate_issued_by",
                table: "contracts",
                column: "certificate_issued_by");

            migrationBuilder.CreateIndex(
                name: "ix_contracts_certificate_number",
                table: "contracts",
                column: "certificate_number",
                unique: true,
                filter: "certificate_number IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_contracts_manually_admitted_by",
                table: "contracts",
                column: "manually_admitted_by");

            migrationBuilder.CreateIndex(
                name: "ix_contracts_stage",
                table: "contracts",
                column: "stage");

            migrationBuilder.CreateIndex(
                name: "ix_state_exam_attempts_confirmed_by",
                table: "state_exam_attempts",
                column: "confirmed_by");

            migrationBuilder.CreateIndex(
                name: "ix_state_exam_attempts_contract_id_taken_on",
                table: "state_exam_attempts",
                columns: new[] { "contract_id", "taken_on" });

            migrationBuilder.CreateIndex(
                name: "ix_state_exam_attempts_recorded_by",
                table: "state_exam_attempts",
                column: "recorded_by");

            migrationBuilder.CreateIndex(
                name: "ix_state_exam_attempts_student_id",
                table: "state_exam_attempts",
                column: "student_id");

            migrationBuilder.AddForeignKey(
                name: "fk_contracts_user_certificate_issued_by",
                table: "contracts",
                column: "certificate_issued_by",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_contracts_user_manually_admitted_by",
                table: "contracts",
                column: "manually_admitted_by",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_school_settings_additional_services_exam_retake_service_id",
                table: "school_settings",
                column: "exam_retake_service_id",
                principalTable: "additional_services",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_contracts_user_certificate_issued_by",
                table: "contracts");

            migrationBuilder.DropForeignKey(
                name: "fk_contracts_user_manually_admitted_by",
                table: "contracts");

            migrationBuilder.DropForeignKey(
                name: "fk_school_settings_additional_services_exam_retake_service_id",
                table: "school_settings");

            migrationBuilder.DropTable(
                name: "state_exam_attempts");

            migrationBuilder.DropIndex(
                name: "ix_school_settings_exam_retake_service_id",
                table: "school_settings");

            migrationBuilder.DropIndex(
                name: "ix_contracts_certificate_issued_by",
                table: "contracts");

            migrationBuilder.DropIndex(
                name: "ix_contracts_certificate_number",
                table: "contracts");

            migrationBuilder.DropIndex(
                name: "ix_contracts_manually_admitted_by",
                table: "contracts");

            migrationBuilder.DropIndex(
                name: "ix_contracts_stage",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "medical_certificate_categories",
                table: "users");

            migrationBuilder.DropColumn(
                name: "medical_certificate_document_id",
                table: "users");

            migrationBuilder.DropColumn(
                name: "medical_certificate_issued_on",
                table: "users");

            migrationBuilder.DropColumn(
                name: "medical_certificate_number",
                table: "users");

            migrationBuilder.DropColumn(
                name: "medical_certificate_reminded_on",
                table: "users");

            migrationBuilder.DropColumn(
                name: "medical_certificate_valid_until",
                table: "users");

            migrationBuilder.DropColumn(
                name: "admission_requires_medical_certificate",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "admission_requires_no_debt",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "admission_requires_practice_hours",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "admission_requires_tests",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "admission_requires_theory",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "admission_test_count",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "admission_theory_percent",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "contract_completion",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "exam_retake_service_id",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "free_exam_retakes",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "medical_certificate_reminder_days",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "not_admitted_policy",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "state_exam_long_retake_after_failures",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "state_exam_long_retake_months",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "state_exam_retake_days",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "state_exam_theory_valid_months",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "students_may_report_state_exam",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "admitted_on",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "certificate_issued_by",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "certificate_issued_on",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "certificate_number",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "manual_admission_reason",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "manually_admitted_at_utc",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "manually_admitted_by",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "stage",
                table: "contracts");
        }
    }
}
