using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NovaDrive.Api.Migrations
{
    /// <inheritdoc />
    public partial class RideCoordinatesAndClosestVehicle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DestinationLocation",
                table: "Rides");

            migrationBuilder.DropColumn(
                name: "PickupLocation",
                table: "Rides");

            migrationBuilder.AddColumn<double>(
                name: "DestinationLocationLatitude",
                table: "Rides",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "DestinationLocationLongitude",
                table: "Rides",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "PickupLocationLatitude",
                table: "Rides",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "PickupLocationLongitude",
                table: "Rides",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DestinationLocationLatitude",
                table: "Rides");

            migrationBuilder.DropColumn(
                name: "DestinationLocationLongitude",
                table: "Rides");

            migrationBuilder.DropColumn(
                name: "PickupLocationLatitude",
                table: "Rides");

            migrationBuilder.DropColumn(
                name: "PickupLocationLongitude",
                table: "Rides");

            migrationBuilder.AddColumn<string>(
                name: "DestinationLocation",
                table: "Rides",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PickupLocation",
                table: "Rides",
                type: "text",
                nullable: true);
        }
    }
}
