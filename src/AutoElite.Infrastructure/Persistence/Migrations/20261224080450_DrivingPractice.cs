using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoElite.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DrivingPractice : Migration
    {
        private static readonly string[] Scripts = ["08-driving-booking-time-follows-slot"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_driving_slots_driving_routes_route_id",
                table: "driving_slots");

            migrationBuilder.DropForeignKey(
                name: "fk_driving_slots_training_ground_training_ground_id",
                table: "driving_slots");

            // The training grounds become places of that kind. The routes are gone: a window without a ground takes that of
            // its route, and a lesson that is still ahead keeps the name of the route as its comment.
            migrationBuilder.RenameTable(name: "training_grounds", newName: "places");
            migrationBuilder.RenameIndex(name: "ix_training_grounds_branch_id", table: "places", newName: "ix_places_branch_id");
            migrationBuilder.Sql("""
                ALTER TABLE places RENAME CONSTRAINT pk_training_grounds TO pk_places;
                ALTER TABLE places RENAME CONSTRAINT fk_training_grounds_branches_branch_id TO fk_places_branches_branch_id;
                """);
            migrationBuilder.AddColumn<string>(
                name: "kind",
                table: "places",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "TrainingGround");
            migrationBuilder.AlterColumn<string>(
                name: "kind",
                table: "places",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(64)",
                oldMaxLength: 64,
                oldDefaultValue: "TrainingGround");
            migrationBuilder.AddColumn<string>(
                name: "map_link",
                table: "places",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);
            migrationBuilder.AddColumn<Guid>(
                name: "held_for_student_id",
                table: "driving_slots",
                type: "uuid",
                nullable: true);

            migrationBuilder.RenameColumn(
                name: "training_ground_id",
                table: "driving_slots",
                newName: "place_id");

            migrationBuilder.RenameIndex(
                name: "ix_driving_slots_training_ground_id",
                table: "driving_slots",
                newName: "ix_driving_slots_place_id");

            migrationBuilder.CreateIndex(
                name: "ix_driving_slots_held_for_student_id",
                table: "driving_slots",
                column: "held_for_student_id");

            migrationBuilder.AddColumn<bool>(
                name: "block_booking_on_overdue_debt",
                table: "school_settings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "book_only_paid_hours",
                table: "school_settings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "booking_horizon_days",
                table: "school_settings",
                type: "integer",
                nullable: false,
                defaultValue: 14);

            migrationBuilder.AddColumn<string>(
                name: "instructor_choice",
                table: "school_settings",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "OwnFirst");

            migrationBuilder.AddColumn<int>(
                name: "max_active_bookings",
                table: "school_settings",
                type: "integer",
                nullable: false,
                defaultValue: 2);

            migrationBuilder.AddColumn<int>(
                name: "max_driving_hours_per_day",
                table: "school_settings",
                type: "integer",
                nullable: false,
                defaultValue: 3);

            migrationBuilder.AddColumn<int>(
                name: "max_driving_hours_per_week",
                table: "school_settings",
                type: "integer",
                nullable: false,
                defaultValue: 6);

            migrationBuilder.AddColumn<string>(
                name: "missed_lesson_consequence",
                table: "school_settings",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "BurnHours");

            migrationBuilder.AddColumn<Guid>(
                name: "missed_lesson_service_id",
                table: "school_settings",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "student_changes_instructor",
                table: "school_settings",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "waiting_list_enabled",
                table: "school_settings",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "waiting_list_hold_minutes",
                table: "school_settings",
                type: "integer",
                nullable: false,
                defaultValue: 30);

            migrationBuilder.AddColumn<int>(
                name: "waiting_list_open_to_all_hours",
                table: "school_settings",
                type: "integer",
                nullable: false,
                defaultValue: 3);

            migrationBuilder.AddColumn<DateTime>(
                name: "held_until_utc",
                table: "driving_slots",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "place_text",
                table: "driving_slots",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "booked_by_user_id",
                table: "driving_bookings",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "booking_comment",
                table: "driving_bookings",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "burned_hours",
                table: "driving_bookings",
                type: "numeric(4,2)",
                precision: 4,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "charged_service_line_id",
                table: "driving_bookings",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "colleague_note",
                table: "driving_bookings",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "forgiven_at_utc",
                table: "driving_bookings",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "forgiven_by_user_id",
                table: "driving_bookings",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "forgiveness_reason",
                table: "driving_bookings",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_late_cancellation",
                table: "driving_bookings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "odometer_km",
                table: "driving_bookings",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "burned_practice_hours",
                table: "contracts",
                type: "numeric(7,2)",
                precision: 7,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "practice_profiles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    contract_id = table.Column<Guid>(type: "uuid", nullable: false),
                    student_id = table.Column<Guid>(type: "uuid", nullable: false),
                    instructor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    open_skill_ids = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    modified_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_practice_profiles", x => x.id);
                    table.ForeignKey(
                        name: "fk_practice_profiles_contracts_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_practice_profiles_user_instructor_id",
                        column: x => x.instructor_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_practice_profiles_user_student_id",
                        column: x => x.student_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "waiting_list_entries",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    contract_id = table.Column<Guid>(type: "uuid", nullable: false),
                    student_id = table.Column<Guid>(type: "uuid", nullable: false),
                    instructor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    day_mask = table.Column<int>(type: "integer", nullable: false),
                    from_time = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    to_time = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    until_date = table.Column<DateOnly>(type: "date", nullable: false),
                    joined_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    status = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    offered_slot_id = table.Column<Guid>(type: "uuid", nullable: true),
                    offer_expires_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    passed_slot_ids = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    modified_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_waiting_list_entries", x => x.id);
                    table.ForeignKey(
                        name: "fk_waiting_list_entries_contracts_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_waiting_list_entries_driving_slots_offered_slot_id",
                        column: x => x.offered_slot_id,
                        principalTable: "driving_slots",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_waiting_list_entries_users_instructor_id",
                        column: x => x.instructor_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_waiting_list_entries_users_student_id",
                        column: x => x.student_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "typical_weeks",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    instructor_id = table.Column<Guid>(type: "uuid", nullable: false),
                    lesson_minutes = table.Column<int>(type: "integer", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uuid", nullable: false),
                    place_id = table.Column<Guid>(type: "uuid", nullable: true),
                    place_text = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    opens_automatically = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    modified_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    windows = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_typical_weeks", x => x.id);
                    table.ForeignKey(
                        name: "fk_typical_weeks_places_place_id",
                        column: x => x.place_id,
                        principalTable: "places",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_typical_weeks_user_instructor_id",
                        column: x => x.instructor_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_typical_weeks_vehicle_vehicle_id",
                        column: x => x.vehicle_id,
                        principalTable: "vehicles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "instructor_changes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    instructor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    changed_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    changed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    practice_profile_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_instructor_changes", x => x.id);
                    table.ForeignKey(
                        name: "fk_instructor_changes_practice_profile_practice_profile_id",
                        column: x => x.practice_profile_id,
                        principalTable: "practice_profiles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_instructor_changes_user_changed_by_user_id",
                        column: x => x.changed_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_instructor_changes_user_instructor_id",
                        column: x => x.instructor_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_school_settings_missed_lesson_service_id",
                table: "school_settings",
                column: "missed_lesson_service_id");

            migrationBuilder.CreateIndex(
                name: "ix_driving_bookings_booked_by_user_id",
                table: "driving_bookings",
                column: "booked_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_driving_bookings_forgiven_by_user_id",
                table: "driving_bookings",
                column: "forgiven_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_instructor_changes_changed_by_user_id",
                table: "instructor_changes",
                column: "changed_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_instructor_changes_instructor_id",
                table: "instructor_changes",
                column: "instructor_id");

            migrationBuilder.CreateIndex(
                name: "ix_instructor_changes_practice_profile_id",
                table: "instructor_changes",
                column: "practice_profile_id");

            migrationBuilder.CreateIndex(
                name: "ix_practice_profiles_contract_id",
                table: "practice_profiles",
                column: "contract_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_practice_profiles_instructor_id",
                table: "practice_profiles",
                column: "instructor_id");

            migrationBuilder.CreateIndex(
                name: "ix_practice_profiles_student_id",
                table: "practice_profiles",
                column: "student_id");

            migrationBuilder.CreateIndex(
                name: "ix_typical_weeks_instructor_id",
                table: "typical_weeks",
                column: "instructor_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_typical_weeks_place_id",
                table: "typical_weeks",
                column: "place_id");

            migrationBuilder.CreateIndex(
                name: "ix_typical_weeks_vehicle_id",
                table: "typical_weeks",
                column: "vehicle_id");

            migrationBuilder.CreateIndex(
                name: "ix_waiting_list_entries_contract_id",
                table: "waiting_list_entries",
                column: "contract_id",
                unique: true,
                filter: "status = 'Waiting'");

            migrationBuilder.CreateIndex(
                name: "ix_waiting_list_entries_instructor_id",
                table: "waiting_list_entries",
                column: "instructor_id");

            migrationBuilder.CreateIndex(
                name: "ix_waiting_list_entries_offered_slot_id",
                table: "waiting_list_entries",
                column: "offered_slot_id",
                unique: true,
                filter: "offered_slot_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_waiting_list_entries_status_joined_at_utc",
                table: "waiting_list_entries",
                columns: new[] { "status", "joined_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_waiting_list_entries_student_id",
                table: "waiting_list_entries",
                column: "student_id");

            migrationBuilder.AddForeignKey(
                name: "fk_driving_bookings_user_booked_by_user_id",
                table: "driving_bookings",
                column: "booked_by_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_driving_bookings_user_forgiven_by_user_id",
                table: "driving_bookings",
                column: "forgiven_by_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_driving_slots_place_place_id",
                table: "driving_slots",
                column: "place_id",
                principalTable: "places",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_driving_slots_user_held_for_student_id",
                table: "driving_slots",
                column: "held_for_student_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_school_settings_additional_services_missed_lesson_service_id",
                table: "school_settings",
                column: "missed_lesson_service_id",
                principalTable: "additional_services",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql("""
                UPDATE driving_slots AS slot
                SET place_id = route.training_ground_id
                FROM driving_routes AS route
                WHERE slot.route_id = route.id AND slot.place_id IS NULL;

                UPDATE driving_bookings AS booking
                SET booking_comment = route.name
                FROM driving_slots AS slot
                JOIN driving_routes AS route ON route.id = slot.route_id
                WHERE booking.driving_slot_id = slot.id AND booking.status = 'Active';
                """);
            migrationBuilder.DropIndex(name: "ix_driving_slots_route_id", table: "driving_slots");
            migrationBuilder.DropColumn(name: "route_id", table: "driving_slots");
            migrationBuilder.DropTable(name: "driving_routes");

            // The skills become a list of the school; their identifiers are fixed, see BuiltInListItems. The grades given so
            // far, kept by the name of the skill, point to its items.
            migrationBuilder.Sql("""
                INSERT INTO list_items (id, list, code, sort_order, is_system, is_hidden, created_at_utc)
                VALUES
                    ('0193c0de-0003-7000-8000-000000000001', 'DrivingSkills', 'VehicleControl', 1, FALSE, FALSE, now()),
                    ('0193c0de-0003-7000-8000-000000000002', 'DrivingSkills', 'GearShifting', 2, FALSE, FALSE, now()),
                    ('0193c0de-0003-7000-8000-000000000003', 'DrivingSkills', 'Manoeuvring', 3, FALSE, FALSE, now()),
                    ('0193c0de-0003-7000-8000-000000000004', 'DrivingSkills', 'TrafficRules', 4, FALSE, FALSE, now()),
                    ('0193c0de-0003-7000-8000-000000000005', 'DrivingSkills', 'Observation', 5, FALSE, FALSE, now()),
                    ('0193c0de-0003-7000-8000-000000000006', 'DrivingSkills', 'CityDriving', 6, FALSE, FALSE, now());

                UPDATE driving_bookings AS booking
                SET skill_grades = (
                    SELECT jsonb_agg(jsonb_build_object('SkillId', skill.id, 'Grade', grade.value -> 'Grade') ORDER BY grade.position)
                    FROM jsonb_array_elements(booking.skill_grades) WITH ORDINALITY AS grade(value, position)
                    JOIN list_items AS skill ON skill.list = 'DrivingSkills' AND skill.code = grade.value ->> 'Skill')
                WHERE jsonb_array_length(booking.skill_grades) > 0;
                """);

            // The student's own instructor is the one of the latest lesson of a contract that is still studied.
            migrationBuilder.Sql("""
                INSERT INTO practice_profiles (id, contract_id, student_id, instructor_id, open_skill_ids, created_at_utc)
                SELECT gen_random_uuid(), contract.id, contract.student_id, latest.instructor_id, '{}', now()
                FROM contracts AS contract
                CROSS JOIN LATERAL (
                    SELECT slot.instructor_id
                    FROM driving_bookings AS booking
                    JOIN driving_slots AS slot ON slot.id = booking.driving_slot_id
                    WHERE booking.contract_id = contract.id AND booking.status <> 'Cancelled'
                    ORDER BY slot.start_utc DESC
                    LIMIT 1) AS latest
                WHERE contract.status = 'Active';
                """);

            DatabaseObjects.Create(migrationBuilder, Scripts);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            DatabaseObjects.Drop(migrationBuilder, Scripts);

            // The grades of the six skills of old go back to their names; those of the skills of the school are lost.
            migrationBuilder.Sql("""
                UPDATE driving_bookings AS booking
                SET skill_grades = COALESCE((
                    SELECT jsonb_agg(jsonb_build_object('Skill', skill.code, 'Grade', grade.value -> 'Grade') ORDER BY grade.position)
                    FROM jsonb_array_elements(booking.skill_grades) WITH ORDINALITY AS grade(value, position)
                    JOIN list_items AS skill ON skill.id = (grade.value ->> 'SkillId')::uuid AND skill.code IS NOT NULL), '[]')
                WHERE jsonb_array_length(booking.skill_grades) > 0;

                DELETE FROM list_items WHERE list = 'DrivingSkills';
                """);

            migrationBuilder.DropForeignKey(
                name: "fk_driving_bookings_user_booked_by_user_id",
                table: "driving_bookings");

            migrationBuilder.DropForeignKey(
                name: "fk_driving_bookings_user_forgiven_by_user_id",
                table: "driving_bookings");

            migrationBuilder.DropForeignKey(
                name: "fk_driving_slots_place_place_id",
                table: "driving_slots");

            migrationBuilder.DropForeignKey(
                name: "fk_driving_slots_user_held_for_student_id",
                table: "driving_slots");

            migrationBuilder.DropForeignKey(
                name: "fk_school_settings_additional_services_missed_lesson_service_id",
                table: "school_settings");

            migrationBuilder.DropTable(
                name: "instructor_changes");

            migrationBuilder.DropTable(
                name: "typical_weeks");

            migrationBuilder.DropTable(
                name: "waiting_list_entries");

            migrationBuilder.DropTable(
                name: "practice_profiles");

            migrationBuilder.DropIndex(
                name: "ix_school_settings_missed_lesson_service_id",
                table: "school_settings");

            migrationBuilder.DropIndex(
                name: "ix_driving_bookings_booked_by_user_id",
                table: "driving_bookings");

            migrationBuilder.DropIndex(
                name: "ix_driving_bookings_forgiven_by_user_id",
                table: "driving_bookings");

            migrationBuilder.DropColumn(
                name: "block_booking_on_overdue_debt",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "book_only_paid_hours",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "booking_horizon_days",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "instructor_choice",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "max_active_bookings",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "max_driving_hours_per_day",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "max_driving_hours_per_week",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "missed_lesson_consequence",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "missed_lesson_service_id",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "student_changes_instructor",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "waiting_list_enabled",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "waiting_list_hold_minutes",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "waiting_list_open_to_all_hours",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "held_until_utc",
                table: "driving_slots");

            migrationBuilder.DropColumn(
                name: "place_text",
                table: "driving_slots");

            migrationBuilder.DropColumn(
                name: "booked_by_user_id",
                table: "driving_bookings");

            migrationBuilder.DropColumn(
                name: "booking_comment",
                table: "driving_bookings");

            migrationBuilder.DropColumn(
                name: "burned_hours",
                table: "driving_bookings");

            migrationBuilder.DropColumn(
                name: "charged_service_line_id",
                table: "driving_bookings");

            migrationBuilder.DropColumn(
                name: "colleague_note",
                table: "driving_bookings");

            migrationBuilder.DropColumn(
                name: "forgiven_at_utc",
                table: "driving_bookings");

            migrationBuilder.DropColumn(
                name: "forgiven_by_user_id",
                table: "driving_bookings");

            migrationBuilder.DropColumn(
                name: "forgiveness_reason",
                table: "driving_bookings");

            migrationBuilder.DropColumn(
                name: "is_late_cancellation",
                table: "driving_bookings");

            migrationBuilder.DropColumn(
                name: "odometer_km",
                table: "driving_bookings");

            migrationBuilder.DropColumn(
                name: "burned_practice_hours",
                table: "contracts");

            migrationBuilder.DropIndex(name: "ix_driving_slots_held_for_student_id", table: "driving_slots");
            migrationBuilder.DropColumn(name: "held_for_student_id", table: "driving_slots");
            migrationBuilder.DropColumn(name: "kind", table: "places");
            migrationBuilder.DropColumn(name: "map_link", table: "places");
            migrationBuilder.Sql("""
                ALTER TABLE places RENAME CONSTRAINT pk_places TO pk_training_grounds;
                ALTER TABLE places RENAME CONSTRAINT fk_places_branches_branch_id TO fk_training_grounds_branches_branch_id;
                """);
            migrationBuilder.RenameIndex(name: "ix_places_branch_id", table: "places", newName: "ix_training_grounds_branch_id");
            migrationBuilder.RenameTable(name: "places", newName: "training_grounds");
            migrationBuilder.AddColumn<Guid>(name: "route_id", table: "driving_slots", type: "uuid", nullable: true);
            migrationBuilder.CreateIndex(name: "ix_driving_slots_route_id", table: "driving_slots", column: "route_id");

            migrationBuilder.RenameColumn(
                name: "place_id",
                table: "driving_slots",
                newName: "training_ground_id");

            migrationBuilder.RenameIndex(
                name: "ix_driving_slots_place_id",
                table: "driving_slots",
                newName: "ix_driving_slots_training_ground_id");

            migrationBuilder.CreateTable(
                name: "driving_routes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    author_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    modified_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    modified_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    training_ground_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_driving_routes", x => x.id);
                    table.ForeignKey(
                        name: "fk_driving_routes_training_ground_training_ground_id",
                        column: x => x.training_ground_id,
                        principalTable: "training_grounds",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_driving_routes_user_author_id",
                        column: x => x.author_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_driving_routes_author_id",
                table: "driving_routes",
                column: "author_id");

            migrationBuilder.CreateIndex(
                name: "ix_driving_routes_training_ground_id",
                table: "driving_routes",
                column: "training_ground_id");

            migrationBuilder.AddForeignKey(
                name: "fk_driving_slots_driving_routes_route_id",
                table: "driving_slots",
                column: "route_id",
                principalTable: "driving_routes",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_driving_slots_training_ground_training_ground_id",
                table: "driving_slots",
                column: "training_ground_id",
                principalTable: "training_grounds",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
