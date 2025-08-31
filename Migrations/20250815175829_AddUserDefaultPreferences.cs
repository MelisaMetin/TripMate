using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TripMate.Migrations
{
    /// <inheritdoc />
    public partial class AddUserDefaultPreferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "PrefAirConditioning",
                table: "AspNetUsers",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PrefAllowsEating",
                table: "AspNetUsers",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PrefAllowsMusic",
                table: "AspNetUsers",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PrefAllowsPets",
                table: "AspNetUsers",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PrefAllowsSmoking",
                table: "AspNetUsers",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PrefMaxLuggageSize",
                table: "AspNetUsers",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PrefPaymentMethods",
                table: "AspNetUsers",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "PrefPickupFlexibility",
                table: "AspNetUsers",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PrefTalkativeness",
                table: "AspNetUsers",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PrefAirConditioning",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "PrefAllowsEating",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "PrefAllowsMusic",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "PrefAllowsPets",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "PrefAllowsSmoking",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "PrefMaxLuggageSize",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "PrefPaymentMethods",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "PrefPickupFlexibility",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "PrefTalkativeness",
                table: "AspNetUsers");
        }
    }
}
