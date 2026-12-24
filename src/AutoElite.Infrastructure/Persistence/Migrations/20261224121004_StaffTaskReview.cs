using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoElite.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class StaffTaskReview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "needs_review",
                table: "staff_tasks",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "priority",
                table: "staff_tasks",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "Normal");

            migrationBuilder.AddColumn<Guid>(
                name: "set_by_user_id",
                table: "staff_tasks",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "source_id",
                table: "staff_tasks",
                type: "uuid",
                nullable: true);

            // Until now whoever created the record had set the task.
            migrationBuilder.Sql(
                """
                UPDATE staff_tasks AS task SET set_by_user_id = task.created_by_user_id
                WHERE EXISTS (SELECT 1 FROM users WHERE users.id = task.created_by_user_id);
                """);

            migrationBuilder.AddColumn<Guid[]>(
                name: "watcher_ids",
                table: "staff_tasks",
                type: "uuid[]",
                nullable: false,
                defaultValue: new Guid[0]);

            migrationBuilder.CreateTable(
                name: "staff_task_comments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    author_id = table.Column<Guid>(type: "uuid", nullable: false),
                    text = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    written_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    staff_task_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_staff_task_comments", x => x.id);
                    table.ForeignKey(
                        name: "fk_staff_task_comments_staff_task_staff_task_id",
                        column: x => x.staff_task_id,
                        principalTable: "staff_tasks",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_staff_task_comments_user_author_id",
                        column: x => x.author_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_staff_tasks_set_by_user_id",
                table: "staff_tasks",
                column: "set_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_staff_tasks_source_id_open",
                table: "staff_tasks",
                column: "source_id",
                unique: true,
                filter: "source_id is not null and status <> 'Done'");

            migrationBuilder.CreateIndex(
                name: "ix_staff_task_comments_author_id",
                table: "staff_task_comments",
                column: "author_id");

            migrationBuilder.CreateIndex(
                name: "ix_staff_task_comments_staff_task_id",
                table: "staff_task_comments",
                column: "staff_task_id");

            migrationBuilder.AddForeignKey(
                name: "fk_staff_tasks_user_set_by_user_id",
                table: "staff_tasks",
                column: "set_by_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_staff_tasks_user_set_by_user_id",
                table: "staff_tasks");

            migrationBuilder.DropTable(
                name: "staff_task_comments");

            migrationBuilder.DropIndex(
                name: "ix_staff_tasks_set_by_user_id",
                table: "staff_tasks");

            migrationBuilder.DropIndex(
                name: "ix_staff_tasks_source_id_open",
                table: "staff_tasks");

            migrationBuilder.DropColumn(
                name: "needs_review",
                table: "staff_tasks");

            migrationBuilder.DropColumn(
                name: "priority",
                table: "staff_tasks");

            migrationBuilder.DropColumn(
                name: "set_by_user_id",
                table: "staff_tasks");

            migrationBuilder.DropColumn(
                name: "source_id",
                table: "staff_tasks");

            migrationBuilder.DropColumn(
                name: "watcher_ids",
                table: "staff_tasks");
        }
    }
}
