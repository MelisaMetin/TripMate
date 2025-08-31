using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TripMate.Migrations
{
    /// <inheritdoc />
    public partial class AddTripIdToNotification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TripId",
                table: "Notifications",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_TripId",
                table: "Notifications",
                column: "TripId");

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_Trips_TripId",
                table: "Notifications",
                column: "TripId",
                principalTable: "Trips",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_Trips_TripId",
                table: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_TripId",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "TripId",
                table: "Notifications");
        }
    }
}
