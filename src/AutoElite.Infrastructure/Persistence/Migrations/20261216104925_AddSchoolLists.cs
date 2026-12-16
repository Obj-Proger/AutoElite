using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoElite.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Adds the school's lists with their built-in items, and moves the source of a lead and the reason it was lost onto
    /// them: each lead keeps its channel as the built-in source of the same name, and each lost lead gets the reason
    /// "Other" with its former reason as the comment.
    /// </summary>
    public partial class AddSchoolLists : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "list_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    list = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    custom_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    is_system = table.Column<bool>(type: "boolean", nullable: false),
                    is_hidden = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    modified_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_list_items", x => x.id);
                });

            // The built-in items; their identifiers are fixed, see BuiltInListItems.
            migrationBuilder.Sql("""
                INSERT INTO list_items (id, list, code, sort_order, is_system, is_hidden, created_at_utc)
                VALUES
                    ('0193c0de-0001-7000-8000-000000000001', 'LeadSources', 'Website', 1, TRUE, FALSE, now()),
                    ('0193c0de-0001-7000-8000-000000000002', 'LeadSources', 'PhoneCall', 2, FALSE, FALSE, now()),
                    ('0193c0de-0001-7000-8000-000000000003', 'LeadSources', 'WalkIn', 3, FALSE, FALSE, now()),
                    ('0193c0de-0001-7000-8000-000000000004', 'LeadSources', 'Referral', 4, FALSE, FALSE, now()),
                    ('0193c0de-0001-7000-8000-000000000005', 'LeadSources', 'SocialMedia', 5, FALSE, FALSE, now()),
                    ('0193c0de-0001-7000-8000-000000000006', 'LeadSources', 'Advertising', 6, FALSE, FALSE, now()),
                    ('0193c0de-0001-7000-8000-000000000007', 'LeadSources', 'Other', 7, FALSE, FALSE, now()),
                    ('0193c0de-0002-7000-8000-000000000001', 'LostReasons', 'TooExpensive', 1, FALSE, FALSE, now()),
                    ('0193c0de-0002-7000-8000-000000000002', 'LostReasons', 'OtherSchool', 2, FALSE, FALSE, now()),
                    ('0193c0de-0002-7000-8000-000000000003', 'LostReasons', 'NoAnswer', 3, FALSE, FALSE, now()),
                    ('0193c0de-0002-7000-8000-000000000004', 'LostReasons', 'ChangedMind', 4, FALSE, FALSE, now()),
                    ('0193c0de-0002-7000-8000-000000000005', 'LostReasons', 'Other', 5, FALSE, FALSE, now());
                """);

            migrationBuilder.AddColumn<Guid>(
                name: "source_id",
                table: "leads",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "lost_reason_id",
                table: "leads",
                type: "uuid",
                nullable: true);

            migrationBuilder.RenameColumn(
                name: "lost_reason",
                table: "leads",
                newName: "lost_comment");

            // A lead keeps its channel as the built-in item of the same code; a lost lead gets the reason "Other",
            // with the reason it was lost for as the comment.
            migrationBuilder.Sql("""
                UPDATE leads AS l
                SET source_id = i.id
                FROM list_items AS i
                WHERE i.list = 'LeadSources' AND i.code = l.source;

                UPDATE leads
                SET lost_reason_id = '0193c0de-0002-7000-8000-000000000005'
                WHERE status = 'Lost';
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "source_id",
                table: "leads",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.DropColumn(
                name: "source",
                table: "leads");

            migrationBuilder.CreateIndex(
                name: "ix_leads_lost_reason_id",
                table: "leads",
                column: "lost_reason_id");

            migrationBuilder.CreateIndex(
                name: "ix_leads_source_id",
                table: "leads",
                column: "source_id");

            migrationBuilder.CreateIndex(
                name: "ix_list_items_list_code",
                table: "list_items",
                columns: new[] { "list", "code" },
                unique: true,
                filter: "code IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_list_items_list_sort_order",
                table: "list_items",
                columns: new[] { "list", "sort_order" });

            migrationBuilder.AddForeignKey(
                name: "fk_leads_list_item_lost_reason_id",
                table: "leads",
                column: "lost_reason_id",
                principalTable: "list_items",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_leads_list_item_source_id",
                table: "leads",
                column: "source_id",
                principalTable: "list_items",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_leads_list_item_lost_reason_id",
                table: "leads");

            migrationBuilder.DropForeignKey(
                name: "fk_leads_list_item_source_id",
                table: "leads");

            migrationBuilder.AddColumn<string>(
                name: "source",
                table: "leads",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "Other");

            // A source the school added has no channel of its own, so it becomes "Other".
            migrationBuilder.Sql("""
                UPDATE leads AS l
                SET source = i.code
                FROM list_items AS i
                WHERE i.id = l.source_id AND i.code IS NOT NULL;

                UPDATE leads AS l
                SET lost_comment = COALESCE(l.lost_comment, COALESCE(i.custom_name, i.code))
                FROM list_items AS i
                WHERE i.id = l.lost_reason_id;
                """);

            migrationBuilder.DropTable(
                name: "list_items");

            migrationBuilder.DropIndex(
                name: "ix_leads_lost_reason_id",
                table: "leads");

            migrationBuilder.DropIndex(
                name: "ix_leads_source_id",
                table: "leads");

            migrationBuilder.DropColumn(
                name: "lost_reason_id",
                table: "leads");

            migrationBuilder.DropColumn(
                name: "source_id",
                table: "leads");

            migrationBuilder.RenameColumn(
                name: "lost_comment",
                table: "leads",
                newName: "lost_reason");
        }
    }
}
