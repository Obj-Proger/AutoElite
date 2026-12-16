using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoElite.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Adds the ways the school takes money to the settings; a school that has settings already keeps taking every way,
    /// as before.
    /// </summary>
    public partial class AddAcceptedPaymentMethods : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string[]>(
                name: "accepted_payment_methods",
                table: "school_settings",
                type: "text[]",
                nullable: false,
                defaultValue: new string[0]);

            migrationBuilder.Sql(
                "UPDATE school_settings SET accepted_payment_methods = ARRAY['Cash', 'BankCard', 'BankTransfer', 'Online'];");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "accepted_payment_methods",
                table: "school_settings");
        }
    }
}
