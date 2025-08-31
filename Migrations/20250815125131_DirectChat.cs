using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TripMate.Migrations
{
    /// <inheritdoc />
    public partial class DirectChat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_Bookings_BookingId",
                table: "Notifications");

            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_Trips_TripId",
                table: "Notifications");

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_Bookings_BookingId",
                table: "Notifications",
                column: "BookingId",
                principalTable: "Bookings",
                principalColumn: "Id",
        onDelete: ReferentialAction.NoAction);   // ⬅️ was SetNull

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_Trips_TripId",
                table: "Notifications",
                column: "TripId",
                principalTable: "Trips",
                principalColumn: "Id",
        onDelete: ReferentialAction.NoAction);   // ⬅️ was SetNull
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_Bookings_BookingId",
                table: "Notifications");

            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_Trips_TripId",
                table: "Notifications");

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_Bookings_BookingId",
                table: "Notifications",
                column: "BookingId",
                principalTable: "Bookings",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_Trips_TripId",
                table: "Notifications",
                column: "TripId",
                principalTable: "Trips",
                principalColumn: "Id");
        }
    }
}
