using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoElite.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Fleet : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "instructor_id",
                table: "vehicles",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "odometer_at_utc",
                table: "vehicles",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "odometer_km",
                table: "vehicles",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "repair_from",
                table: "vehicles",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "repair_reason",
                table: "vehicles",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "repair_until",
                table: "vehicles",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "expired_insurance_closes_windows",
                table: "school_settings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "instructors_keep_journal",
                table: "school_settings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "maintenance_warning_days",
                table: "school_settings",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "maintenance_warning_km",
                table: "school_settings",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "odometer_required",
                table: "school_settings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int[]>(
                name: "paper_reminder_days",
                table: "school_settings",
                type: "integer[]",
                nullable: false,
                defaultValue: new int[0]);

            // A school that already works gets the rules a new one starts with.
            migrationBuilder.Sql("""
                UPDATE school_settings
                SET expired_insurance_closes_windows = TRUE,
                    instructors_keep_journal = TRUE,
                    maintenance_warning_days = 14,
                    maintenance_warning_km = 1000,
                    paper_reminder_days = ARRAY[30, 7, 1];
                """);

            migrationBuilder.AddColumn<bool>(
                name: "is_paused",
                table: "driving_slots",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // The kinds of papers and works become lists of the school; their identifiers are fixed, see BuiltInListItems.
            migrationBuilder.Sql("""
                INSERT INTO list_items (id, list, code, sort_order, is_system, is_hidden, created_at_utc)
                VALUES
                    ('0193c0de-0004-7000-8000-000000000001', 'VehiclePapers', 'Insurance', 1, TRUE, FALSE, now()),
                    ('0193c0de-0004-7000-8000-000000000002', 'VehiclePapers', 'Inspection', 2, FALSE, FALSE, now()),
                    ('0193c0de-0004-7000-8000-000000000003', 'VehiclePapers', 'Registration', 3, FALSE, FALSE, now()),
                    ('0193c0de-0004-7000-8000-000000000004', 'VehiclePapers', 'ComprehensiveInsurance', 4, FALSE, FALSE, now()),
                    ('0193c0de-0004-7000-8000-000000000005', 'VehiclePapers', 'Other', 5, FALSE, FALSE, now()),
                    ('0193c0de-0005-7000-8000-000000000001', 'VehicleWorks', 'OilChange', 1, FALSE, FALSE, now()),
                    ('0193c0de-0005-7000-8000-000000000002', 'VehicleWorks', 'Service', 2, FALSE, FALSE, now()),
                    ('0193c0de-0005-7000-8000-000000000003', 'VehicleWorks', 'BrakePads', 3, FALSE, FALSE, now()),
                    ('0193c0de-0005-7000-8000-000000000004', 'VehicleWorks', 'BrakeFluid', 4, FALSE, FALSE, now()),
                    ('0193c0de-0005-7000-8000-000000000005', 'VehicleWorks', 'TimingBelt', 5, FALSE, FALSE, now()),
                    ('0193c0de-0005-7000-8000-000000000006', 'VehicleWorks', 'SeasonalTyres', 6, FALSE, FALSE, now()),
                    ('0193c0de-0005-7000-8000-000000000007', 'VehicleWorks', 'Other', 7, FALSE, FALSE, now());
                """);

            migrationBuilder.CreateTable(
                name: "maintenance_rules",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    work_id = table.Column<Guid>(type: "uuid", nullable: false),
                    every_km = table.Column<int>(type: "integer", nullable: true),
                    every_months = table.Column<int>(type: "integer", nullable: true),
                    last_done_on = table.Column<DateOnly>(type: "date", nullable: false),
                    last_done_km = table.Column<int>(type: "integer", nullable: false),
                    reminded_of = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    vehicle_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_maintenance_rules", x => x.id);
                    table.ForeignKey(
                        name: "fk_maintenance_rules_list_items_work_id",
                        column: x => x.work_id,
                        principalTable: "list_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_maintenance_rules_vehicle_vehicle_id",
                        column: x => x.vehicle_id,
                        principalTable: "vehicles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "vehicle_events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    work_id = table.Column<Guid>(type: "uuid", nullable: true),
                    happened_on = table.Column<DateOnly>(type: "date", nullable: false),
                    odometer_km = table.Column<int>(type: "integer", nullable: true),
                    comment = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    recorded_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    cost_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: true),
                    cost_currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    modified_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_vehicle_events", x => x.id);
                    table.ForeignKey(
                        name: "fk_vehicle_events_list_items_work_id",
                        column: x => x.work_id,
                        principalTable: "list_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_vehicle_events_users_recorded_by_user_id",
                        column: x => x.recorded_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_vehicle_events_vehicles_vehicle_id",
                        column: x => x.vehicle_id,
                        principalTable: "vehicles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "vehicle_papers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind_id = table.Column<Guid>(type: "uuid", nullable: false),
                    number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    valid_from = table.Column<DateOnly>(type: "date", nullable: true),
                    valid_until = table.Column<DateOnly>(type: "date", nullable: true),
                    note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    reminded_days_before = table.Column<int>(type: "integer", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    modified_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_vehicle_papers", x => x.id);
                    table.ForeignKey(
                        name: "fk_vehicle_papers_list_items_kind_id",
                        column: x => x.kind_id,
                        principalTable: "list_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_vehicle_papers_vehicles_vehicle_id",
                        column: x => x.vehicle_id,
                        principalTable: "vehicles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_vehicles_instructor_id",
                table: "vehicles",
                column: "instructor_id");

            migrationBuilder.CreateIndex(
                name: "ix_maintenance_rules_vehicle_id_work_id",
                table: "maintenance_rules",
                columns: new[] { "vehicle_id", "work_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_maintenance_rules_work_id",
                table: "maintenance_rules",
                column: "work_id");

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_events_recorded_by_user_id",
                table: "vehicle_events",
                column: "recorded_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_events_vehicle_id_happened_on",
                table: "vehicle_events",
                columns: new[] { "vehicle_id", "happened_on" });

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_events_work_id",
                table: "vehicle_events",
                column: "work_id");

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_papers_kind_id",
                table: "vehicle_papers",
                column: "kind_id");

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_papers_valid_until",
                table: "vehicle_papers",
                column: "valid_until");

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_papers_vehicle_id_kind_id",
                table: "vehicle_papers",
                columns: new[] { "vehicle_id", "kind_id" });

            migrationBuilder.AddForeignKey(
                name: "fk_vehicles_users_instructor_id",
                table: "vehicles",
                column: "instructor_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_vehicles_users_instructor_id",
                table: "vehicles");

            migrationBuilder.DropTable(
                name: "maintenance_rules");

            migrationBuilder.DropTable(
                name: "vehicle_events");

            migrationBuilder.DropTable(
                name: "vehicle_papers");

            migrationBuilder.Sql("DELETE FROM list_items WHERE list IN ('VehiclePapers', 'VehicleWorks');");

            migrationBuilder.DropIndex(
                name: "ix_vehicles_instructor_id",
                table: "vehicles");

            migrationBuilder.DropColumn(
                name: "instructor_id",
                table: "vehicles");

            migrationBuilder.DropColumn(
                name: "odometer_at_utc",
                table: "vehicles");

            migrationBuilder.DropColumn(
                name: "odometer_km",
                table: "vehicles");

            migrationBuilder.DropColumn(
                name: "repair_from",
                table: "vehicles");

            migrationBuilder.DropColumn(
                name: "repair_reason",
                table: "vehicles");

            migrationBuilder.DropColumn(
                name: "repair_until",
                table: "vehicles");

            migrationBuilder.DropColumn(
                name: "expired_insurance_closes_windows",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "instructors_keep_journal",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "maintenance_warning_days",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "maintenance_warning_km",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "odometer_required",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "paper_reminder_days",
                table: "school_settings");

            // A window closed for its vehicle stays withdrawn: the earlier version does not open it again.
            migrationBuilder.DropColumn(
                name: "is_paused",
                table: "driving_slots");
        }
    }
}
