using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoElite.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ExamConduct : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "practice_exam_minutes",
                table: "school_settings",
                type: "integer",
                nullable: false,
                defaultValue: 120);

            migrationBuilder.AddColumn<int>(
                name: "theory_exam_minutes",
                table: "school_settings",
                type: "integer",
                nullable: false,
                defaultValue: 60);

            migrationBuilder.AddColumn<decimal>(
                name: "exam_hour",
                table: "pay_rates",
                type: "numeric(14,2)",
                precision: 14,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "duration_minutes",
                table: "exams",
                type: "integer",
                nullable: false,
                defaultValue: 60);

            migrationBuilder.AddColumn<Guid>(
                name: "examiner_id",
                table: "exams",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_exams_examiner_id",
                table: "exams",
                column: "examiner_id");

            migrationBuilder.AddForeignKey(
                name: "fk_exams_user_examiner_id",
                table: "exams",
                column: "examiner_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            // Theory exams were conducted by the instructor of the group, practice ones by whoever recorded the first result.
            migrationBuilder.Sql(
                """
                UPDATE exams SET examiner_id = study_groups.theory_instructor_id
                FROM study_groups WHERE study_groups.id = exams.group_id AND exams.kind = 'Theory';
                UPDATE exams SET duration_minutes = 120, examiner_id =
                    (SELECT recorded_by_user_id FROM exam_results WHERE exam_results.exam_id = exams.id ORDER BY recorded_at_utc LIMIT 1)
                WHERE kind = 'Practice';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_exams_user_examiner_id",
                table: "exams");

            migrationBuilder.DropIndex(
                name: "ix_exams_examiner_id",
                table: "exams");

            migrationBuilder.DropColumn(
                name: "practice_exam_minutes",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "theory_exam_minutes",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "exam_hour",
                table: "pay_rates");

            migrationBuilder.DropColumn(
                name: "duration_minutes",
                table: "exams");

            migrationBuilder.DropColumn(
                name: "examiner_id",
                table: "exams");
        }
    }
}
