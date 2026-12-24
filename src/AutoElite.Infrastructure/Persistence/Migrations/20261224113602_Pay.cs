using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoElite.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Pay : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "pay_adjustments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    month = table.Column<DateOnly>(type: "date", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    entered_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    modified_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pay_adjustments", x => x.id);
                    table.ForeignKey(
                        name: "fk_pay_adjustments_user_entered_by_user_id",
                        column: x => x.entered_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_pay_adjustments_user_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "pay_periods",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    month = table.Column<DateOnly>(type: "date", nullable: false),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    closed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    closed_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    modified_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pay_periods", x => x.id);
                    table.ForeignKey(
                        name: "fk_pay_periods_user_closed_by_user_id",
                        column: x => x.closed_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "pay_rates",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    starts_on = table.Column<DateOnly>(type: "date", nullable: false),
                    driving_hour = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: true),
                    theory_hour = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: true),
                    burnt_percent = table.Column<int>(type: "integer", nullable: false),
                    monthly_salary = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    modified_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pay_rates", x => x.id);
                    table.ForeignKey(
                        name: "fk_pay_rates_user_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "pay_statements",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pay_period_id = table.Column<Guid>(type: "uuid", nullable: false),
                    lines = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pay_statements", x => x.id);
                    table.ForeignKey(
                        name: "fk_pay_statements_pay_periods_pay_period_id",
                        column: x => x.pay_period_id,
                        principalTable: "pay_periods",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_pay_statements_user_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_pay_adjustments_entered_by_user_id",
                table: "pay_adjustments",
                column: "entered_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_pay_adjustments_month",
                table: "pay_adjustments",
                column: "month");

            migrationBuilder.CreateIndex(
                name: "ix_pay_adjustments_user_id",
                table: "pay_adjustments",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_pay_periods_closed_by_user_id",
                table: "pay_periods",
                column: "closed_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_pay_periods_month",
                table: "pay_periods",
                column: "month",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pay_rates_user_id_starts_on",
                table: "pay_rates",
                columns: new[] { "user_id", "starts_on" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pay_statements_pay_period_id",
                table: "pay_statements",
                column: "pay_period_id");

            migrationBuilder.CreateIndex(
                name: "ix_pay_statements_user_id",
                table: "pay_statements",
                column: "user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pay_adjustments");

            migrationBuilder.DropTable(
                name: "pay_rates");

            migrationBuilder.DropTable(
                name: "pay_statements");

            migrationBuilder.DropTable(
                name: "pay_periods");
        }
    }
}
