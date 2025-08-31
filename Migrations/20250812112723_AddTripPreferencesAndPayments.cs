using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TripMate.Migrations
{
    /// <inheritdoc />
    public partial class AddTripPreferencesAndPayments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AirConditioning",
                table: "Trips",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AllowsEating",
                table: "Trips",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AllowsMusic",
                table: "Trips",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AllowsPets",
                table: "Trips",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AllowsSmoking",
                table: "Trips",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxLuggageSize",
                table: "Trips",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PaymentMethods",
                table: "Trips",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "PickupFlexibility",
                table: "Trips",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Talkativeness",
                table: "Trips",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AirConditioning",
                table: "Trips");

            migrationBuilder.DropColumn(
                name: "AllowsEating",
                table: "Trips");

            migrationBuilder.DropColumn(
                name: "AllowsMusic",
                table: "Trips");

            migrationBuilder.DropColumn(
                name: "AllowsPets",
                table: "Trips");

            migrationBuilder.DropColumn(
                name: "AllowsSmoking",
                table: "Trips");

            migrationBuilder.DropColumn(
                name: "MaxLuggageSize",
                table: "Trips");

            migrationBuilder.DropColumn(
                name: "PaymentMethods",
                table: "Trips");

            migrationBuilder.DropColumn(
                name: "PickupFlexibility",
                table: "Trips");

            migrationBuilder.DropColumn(
                name: "Talkativeness",
                table: "Trips");
        }
    }
}
