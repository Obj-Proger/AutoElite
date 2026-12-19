using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoElite.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Theory : Migration
    {
        private static readonly string[] Scripts = ["07-theory-lesson-overlap-deferred"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "academic_hours",
                table: "theory_lessons",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "classroom_id",
                table: "theory_lessons",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "format",
                table: "theory_lessons",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "InPerson");

            migrationBuilder.AddColumn<string>(
                name: "parts",
                table: "theory_lessons",
                type: "jsonb",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<string>(
                name: "video_link",
                table: "theory_lessons",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "format",
                table: "study_groups",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "InPerson");

            migrationBuilder.AddColumn<string>(
                name: "template",
                table: "study_groups",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "video_link",
                table: "study_groups",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "academic_break_minutes",
                table: "school_settings",
                type: "integer",
                nullable: false,
                defaultValue: 10);

            migrationBuilder.AddColumn<int>(
                name: "academic_hour_minutes",
                table: "school_settings",
                type: "integer",
                nullable: false,
                defaultValue: 45);

            migrationBuilder.AddColumn<bool>(
                name: "group_make_up",
                table: "school_settings",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "individual_make_up",
                table: "school_settings",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "material_visibility",
                table: "school_settings",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "AfterLesson");

            migrationBuilder.AddColumn<int>(
                name: "online_join_lead_minutes",
                table: "school_settings",
                type: "integer",
                nullable: false,
                defaultValue: 15);

            migrationBuilder.AddColumn<bool>(
                name: "self_study_credit",
                table: "school_settings",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "self_study_pass_percent",
                table: "school_settings",
                type: "integer",
                nullable: false,
                defaultValue: 80);

            migrationBuilder.AddColumn<bool>(
                name: "is_guest",
                table: "lesson_attendance",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "transferred_from_group_id",
                table: "group_enrollments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "academic_hours",
                table: "course_topics",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid[]>(
                name: "test_topic_ids",
                table: "course_topics",
                type: "uuid[]",
                nullable: false,
                defaultValue: new Guid[0]);

            migrationBuilder.CreateTable(
                name: "classrooms",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    capacity = table.Column<int>(type: "integer", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    modified_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_classrooms", x => x.id);
                    table.ForeignKey(
                        name: "fk_classrooms_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "group_topic_openings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    topic_id = table.Column<Guid>(type: "uuid", nullable: false),
                    opened_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    opened_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    study_group_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_group_topic_openings", x => x.id);
                    table.ForeignKey(
                        name: "fk_group_topic_openings_course_topics_topic_id",
                        column: x => x.topic_id,
                        principalTable: "course_topics",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_group_topic_openings_study_group_study_group_id",
                        column: x => x.study_group_id,
                        principalTable: "study_groups",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_group_topic_openings_user_opened_by_user_id",
                        column: x => x.opened_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "lesson_guests",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    contract_id = table.Column<Guid>(type: "uuid", nullable: false),
                    student_id = table.Column<Guid>(type: "uuid", nullable: false),
                    added_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    added_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    theory_lesson_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lesson_guests", x => x.id);
                    table.ForeignKey(
                        name: "fk_lesson_guests_contracts_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_lesson_guests_theory_lesson_theory_lesson_id",
                        column: x => x.theory_lesson_id,
                        principalTable: "theory_lessons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_lesson_guests_user_added_by_user_id",
                        column: x => x.added_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_lesson_guests_user_student_id",
                        column: x => x.student_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "non_working_days",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    modified_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_non_working_days", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "topic_checks",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    contract_id = table.Column<Guid>(type: "uuid", nullable: false),
                    student_id = table.Column<Guid>(type: "uuid", nullable: false),
                    topic_id = table.Column<Guid>(type: "uuid", nullable: false),
                    question_ids = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    started_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    submitted_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    correct_count = table.Column<int>(type: "integer", nullable: true),
                    passed = table.Column<bool>(type: "boolean", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    modified_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_topic_checks", x => x.id);
                    table.ForeignKey(
                        name: "fk_topic_checks_contracts_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_topic_checks_course_topics_topic_id",
                        column: x => x.topic_id,
                        principalTable: "course_topics",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_topic_checks_user_student_id",
                        column: x => x.student_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "topic_materials",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    course_id = table.Column<Guid>(type: "uuid", nullable: false),
                    topic_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    url = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    body = table.Column<string>(type: "character varying(100000)", maxLength: 100000, nullable: true),
                    document_id = table.Column<Guid>(type: "uuid", nullable: true),
                    minutes = table.Column<int>(type: "integer", nullable: true),
                    position = table.Column<int>(type: "integer", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    modified_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_topic_materials", x => x.id);
                    table.ForeignKey(
                        name: "fk_topic_materials_course_topics_topic_id",
                        column: x => x.topic_id,
                        principalTable: "course_topics",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_topic_materials_courses_course_id",
                        column: x => x.course_id,
                        principalTable: "courses",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_topic_materials_documents_document_id",
                        column: x => x.document_id,
                        principalTable: "documents",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "topic_credits",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    contract_id = table.Column<Guid>(type: "uuid", nullable: false),
                    student_id = table.Column<Guid>(type: "uuid", nullable: false),
                    topic_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    credited_on = table.Column<DateOnly>(type: "date", nullable: false),
                    credited_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    check_id = table.Column<Guid>(type: "uuid", nullable: true),
                    comment = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    modified_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_topic_credits", x => x.id);
                    table.ForeignKey(
                        name: "fk_topic_credits_contracts_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_topic_credits_course_topics_topic_id",
                        column: x => x.topic_id,
                        principalTable: "course_topics",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_topic_credits_topic_checks_check_id",
                        column: x => x.check_id,
                        principalTable: "topic_checks",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_topic_credits_user_credited_by_user_id",
                        column: x => x.credited_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_topic_credits_user_student_id",
                        column: x => x.student_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_theory_lessons_classroom_id",
                table: "theory_lessons",
                column: "classroom_id");

            migrationBuilder.CreateIndex(
                name: "ix_group_enrollments_transferred_from_group_id",
                table: "group_enrollments",
                column: "transferred_from_group_id");

            migrationBuilder.CreateIndex(
                name: "ix_classrooms_branch_id_name",
                table: "classrooms",
                columns: new[] { "branch_id", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_group_topic_openings_opened_by_user_id",
                table: "group_topic_openings",
                column: "opened_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_group_topic_openings_study_group_id_topic_id",
                table: "group_topic_openings",
                columns: new[] { "study_group_id", "topic_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_group_topic_openings_topic_id",
                table: "group_topic_openings",
                column: "topic_id");

            migrationBuilder.CreateIndex(
                name: "ix_lesson_guests_added_by_user_id",
                table: "lesson_guests",
                column: "added_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_lesson_guests_contract_id",
                table: "lesson_guests",
                column: "contract_id");

            migrationBuilder.CreateIndex(
                name: "ix_lesson_guests_student_id",
                table: "lesson_guests",
                column: "student_id");

            migrationBuilder.CreateIndex(
                name: "ix_lesson_guests_theory_lesson_id_contract_id",
                table: "lesson_guests",
                columns: new[] { "theory_lesson_id", "contract_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_non_working_days_start_date",
                table: "non_working_days",
                column: "start_date");

            migrationBuilder.CreateIndex(
                name: "ix_topic_checks_contract_id_topic_id",
                table: "topic_checks",
                columns: new[] { "contract_id", "topic_id" });

            migrationBuilder.CreateIndex(
                name: "ix_topic_checks_student_id",
                table: "topic_checks",
                column: "student_id");

            migrationBuilder.CreateIndex(
                name: "ix_topic_checks_topic_id",
                table: "topic_checks",
                column: "topic_id");

            migrationBuilder.CreateIndex(
                name: "ix_topic_credits_check_id",
                table: "topic_credits",
                column: "check_id");

            migrationBuilder.CreateIndex(
                name: "ix_topic_credits_contract_id_topic_id",
                table: "topic_credits",
                columns: new[] { "contract_id", "topic_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_topic_credits_credited_by_user_id",
                table: "topic_credits",
                column: "credited_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_topic_credits_student_id",
                table: "topic_credits",
                column: "student_id");

            migrationBuilder.CreateIndex(
                name: "ix_topic_credits_topic_id",
                table: "topic_credits",
                column: "topic_id");

            migrationBuilder.CreateIndex(
                name: "ix_topic_materials_course_id",
                table: "topic_materials",
                column: "course_id");

            migrationBuilder.CreateIndex(
                name: "ix_topic_materials_document_id",
                table: "topic_materials",
                column: "document_id");

            migrationBuilder.CreateIndex(
                name: "ix_topic_materials_topic_id_position",
                table: "topic_materials",
                columns: new[] { "topic_id", "position" });

            migrationBuilder.AddForeignKey(
                name: "fk_group_enrollments_study_group_transferred_from_group_id",
                table: "group_enrollments",
                column: "transferred_from_group_id",
                principalTable: "study_groups",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_theory_lessons_classrooms_classroom_id",
                table: "theory_lessons",
                column: "classroom_id",
                principalTable: "classrooms",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            // Written by hand: each lesson covers its topic for as many academic hours as its length holds (45 minutes
            // and a 10-minute break), numbered on from the hours earlier lessons of the group gave the topic.
            migrationBuilder.Sql(
                """
                WITH sized AS (
                    SELECT id, group_id, topic_id, start_utc,
                           GREATEST(1, LEAST(6, ROUND((EXTRACT(EPOCH FROM end_utc - start_utc) / 60 + 10) / 55.0)))::int AS hours
                    FROM theory_lessons),
                numbered AS (
                    SELECT id, topic_id, hours,
                           COALESCE(SUM(hours) OVER (
                               PARTITION BY group_id, topic_id ORDER BY start_utc, id
                               ROWS BETWEEN UNBOUNDED PRECEDING AND 1 PRECEDING), 0)::int AS before
                    FROM sized)
                UPDATE theory_lessons AS lesson
                SET academic_hours = numbered.hours,
                    parts = jsonb_build_array(jsonb_build_object(
                        'TopicId', numbered.topic_id,
                        'FirstHour', numbered.before + 1,
                        'LastHour', numbered.before + numbered.hours))
                FROM numbered
                WHERE lesson.id = numbered.id;
                """);

            // Written by hand: the objects EF Core does not model (see DatabaseObjects).
            DatabaseObjects.Create(migrationBuilder, Scripts);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            DatabaseObjects.Drop(migrationBuilder, Scripts);

            migrationBuilder.DropForeignKey(
                name: "fk_group_enrollments_study_group_transferred_from_group_id",
                table: "group_enrollments");

            migrationBuilder.DropForeignKey(
                name: "fk_theory_lessons_classrooms_classroom_id",
                table: "theory_lessons");

            migrationBuilder.DropTable(
                name: "classrooms");

            migrationBuilder.DropTable(
                name: "group_topic_openings");

            migrationBuilder.DropTable(
                name: "lesson_guests");

            migrationBuilder.DropTable(
                name: "non_working_days");

            migrationBuilder.DropTable(
                name: "topic_credits");

            migrationBuilder.DropTable(
                name: "topic_materials");

            migrationBuilder.DropTable(
                name: "topic_checks");

            migrationBuilder.DropIndex(
                name: "ix_theory_lessons_classroom_id",
                table: "theory_lessons");

            migrationBuilder.DropIndex(
                name: "ix_group_enrollments_transferred_from_group_id",
                table: "group_enrollments");

            migrationBuilder.DropColumn(
                name: "academic_hours",
                table: "theory_lessons");

            migrationBuilder.DropColumn(
                name: "classroom_id",
                table: "theory_lessons");

            migrationBuilder.DropColumn(
                name: "format",
                table: "theory_lessons");

            migrationBuilder.DropColumn(
                name: "parts",
                table: "theory_lessons");

            migrationBuilder.DropColumn(
                name: "video_link",
                table: "theory_lessons");

            migrationBuilder.DropColumn(
                name: "format",
                table: "study_groups");

            migrationBuilder.DropColumn(
                name: "template",
                table: "study_groups");

            migrationBuilder.DropColumn(
                name: "video_link",
                table: "study_groups");

            migrationBuilder.DropColumn(
                name: "academic_break_minutes",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "academic_hour_minutes",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "group_make_up",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "individual_make_up",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "material_visibility",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "online_join_lead_minutes",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "self_study_credit",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "self_study_pass_percent",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "is_guest",
                table: "lesson_attendance");

            migrationBuilder.DropColumn(
                name: "transferred_from_group_id",
                table: "group_enrollments");

            migrationBuilder.DropColumn(
                name: "academic_hours",
                table: "course_topics");

            migrationBuilder.DropColumn(
                name: "test_topic_ids",
                table: "course_topics");
        }
    }
}
