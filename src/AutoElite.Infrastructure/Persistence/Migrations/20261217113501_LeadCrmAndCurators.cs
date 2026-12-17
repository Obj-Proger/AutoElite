using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoElite.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Bundle 34, the lead work of the office: the advertisement a website lead came by, the next contact with its
    /// reminder, the journal of assignments and contacts, the rules of giving leads to managers and of their limits, the
    /// lost reason «the schedule did not suit», and the curator of a student's contract. Existing contracts get the
    /// manager of the lead they came from, or the manager who drew them up, as their curator.
    /// </summary>
    public partial class LeadCrmAndCurators : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "lead_distribution",
                table: "school_settings",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "FirstToTake");

            migrationBuilder.AddColumn<string>(
                name: "lead_limit_exceptions",
                table: "school_settings",
                type: "jsonb",
                nullable: true,
                defaultValue: "[]");

            migrationBuilder.AddColumn<string>(
                name: "lead_limit_mode",
                table: "school_settings",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "PerManager");

            migrationBuilder.AddColumn<TimeSpan>(
                name: "next_contact_reminder_lead_time",
                table: "school_settings",
                type: "interval",
                nullable: false,
                defaultValue: new TimeSpan(0, 0, 0, 0, 0));

            migrationBuilder.AddColumn<int>(
                name: "shared_lead_limit",
                table: "school_settings",
                type: "integer",
                nullable: false,
                defaultValue: 10);

            migrationBuilder.AddColumn<string>(
                name: "attribution",
                table: "leads",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "next_contact_at_utc",
                table: "leads",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "next_contact_note",
                table: "leads",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "next_contact_reminded_at_utc",
                table: "leads",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "next_contact_set_by_user_id",
                table: "leads",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "curator_assigned_at_utc",
                table: "contracts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "curator_id",
                table: "contracts",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "lead_activities",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    occurred_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    manager_id = table.Column<Guid>(type: "uuid", nullable: true),
                    contact_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    text = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    lead_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lead_activities", x => x.id);
                    table.ForeignKey(
                        name: "fk_lead_activities_lead_lead_id",
                        column: x => x.lead_id,
                        principalTable: "leads",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_lead_activities_user_by_user_id",
                        column: x => x.by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_lead_activities_user_manager_id",
                        column: x => x.manager_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_leads_next_contact_at_utc",
                table: "leads",
                column: "next_contact_at_utc",
                filter: "next_contact_at_utc IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_leads_next_contact_set_by_user_id",
                table: "leads",
                column: "next_contact_set_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_contracts_curator_id",
                table: "contracts",
                column: "curator_id");

            migrationBuilder.CreateIndex(
                name: "ix_lead_activities_by_user_id",
                table: "lead_activities",
                column: "by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_lead_activities_lead_id",
                table: "lead_activities",
                column: "lead_id");

            migrationBuilder.CreateIndex(
                name: "ix_lead_activities_manager_id_kind_occurred_at_utc",
                table: "lead_activities",
                columns: new[] { "manager_id", "kind", "occurred_at_utc" });

            migrationBuilder.AddForeignKey(
                name: "fk_contracts_user_curator_id",
                table: "contracts",
                column: "curator_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_leads_user_next_contact_set_by_user_id",
                table: "leads",
                column: "next_contact_set_by_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        
            // The lost reason «the schedule did not suit» goes before «Other», which stays last.
            migrationBuilder.Sql("""
                UPDATE list_items SET sort_order = sort_order + 1
                WHERE list = 'LostReasons'
                  AND sort_order >= (SELECT sort_order FROM list_items WHERE id = '0193c0de-0002-7000-8000-000000000005')
                  AND NOT EXISTS (SELECT 1 FROM list_items WHERE id = '0193c0de-0002-7000-8000-000000000006');
                INSERT INTO list_items (id, list, code, sort_order, is_system, is_hidden, created_at_utc)
                SELECT '0193c0de-0002-7000-8000-000000000006', 'LostReasons', 'ScheduleMismatch',
                       COALESCE((SELECT sort_order - 1 FROM list_items WHERE id = '0193c0de-0002-7000-8000-000000000005'), 6),
                       FALSE, FALSE, now()
                ON CONFLICT (id) DO NOTHING;
                """);

            // The curator of a contract is the manager of the lead it came from, or else the manager who drew it up.
            migrationBuilder.Sql("""
                UPDATE contracts AS c SET curator_id = l.manager_id, curator_assigned_at_utc = c.created_at_utc
                FROM leads AS l
                WHERE l.contract_id = c.id AND l.manager_id IS NOT NULL AND c.curator_id IS NULL;
                UPDATE contracts AS c SET curator_id = c.created_by_user_id, curator_assigned_at_utc = c.created_at_utc
                WHERE c.curator_id IS NULL
                  AND EXISTS (SELECT 1 FROM user_role_assignments AS r WHERE r.user_id = c.created_by_user_id AND r.role = 'Manager');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_contracts_user_curator_id",
                table: "contracts");

            migrationBuilder.DropForeignKey(
                name: "fk_leads_user_next_contact_set_by_user_id",
                table: "leads");

            migrationBuilder.DropTable(
                name: "lead_activities");

            migrationBuilder.DropIndex(
                name: "ix_leads_next_contact_at_utc",
                table: "leads");

            migrationBuilder.DropIndex(
                name: "ix_leads_next_contact_set_by_user_id",
                table: "leads");

            migrationBuilder.DropIndex(
                name: "ix_contracts_curator_id",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "lead_distribution",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "lead_limit_exceptions",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "lead_limit_mode",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "next_contact_reminder_lead_time",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "shared_lead_limit",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "attribution",
                table: "leads");

            migrationBuilder.DropColumn(
                name: "next_contact_at_utc",
                table: "leads");

            migrationBuilder.DropColumn(
                name: "next_contact_note",
                table: "leads");

            migrationBuilder.DropColumn(
                name: "next_contact_reminded_at_utc",
                table: "leads");

            migrationBuilder.DropColumn(
                name: "next_contact_set_by_user_id",
                table: "leads");

            migrationBuilder.DropColumn(
                name: "curator_assigned_at_utc",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "curator_id",
                table: "contracts");
        }
    }
}
