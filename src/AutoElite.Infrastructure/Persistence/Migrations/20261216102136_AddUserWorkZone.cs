using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoElite.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Adds the work zone of a user: every branch, or the other branches besides their own. Users without a branch saw
    /// the whole school before and are marked as working in every branch.
    /// </summary>
    public partial class AddUserWorkZone : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "works_in_all_branches",
                table: "users",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid[]>(
                name: "zone_branch_ids",
                table: "users",
                type: "uuid[]",
                nullable: false,
                defaultValue: new Guid[0]);

            migrationBuilder.Sql("UPDATE users SET works_in_all_branches = TRUE WHERE branch_id IS NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "works_in_all_branches",
                table: "users");

            migrationBuilder.DropColumn(
                name: "zone_branch_ids",
                table: "users");
        }
    }
}
