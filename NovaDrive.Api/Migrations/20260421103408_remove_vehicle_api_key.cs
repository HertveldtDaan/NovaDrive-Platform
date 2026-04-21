using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NovaDrive.Api.Migrations
{
    /// <inheritdoc />
    public partial class remove_vehicle_api_key : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Vehicles_ApiKeyHash",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "ApiKeyCreatedAt",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "ApiKeyHash",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "ApiKeyLastUsedAt",
                table: "Vehicles");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ApiKeyCreatedAt",
                table: "Vehicles",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "ApiKeyHash",
                table: "Vehicles",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ApiKeyLastUsedAt",
                table: "Vehicles",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Vehicles_ApiKeyHash",
                table: "Vehicles",
                column: "ApiKeyHash",
                unique: true);
        }
    }
}
