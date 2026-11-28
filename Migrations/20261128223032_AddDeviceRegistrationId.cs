using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LabControlApi.Migrations
{
    /// <inheritdoc />
    public partial class AddDeviceRegistrationId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UserDevices_DeviceToken",
                table: "UserDevices");

            migrationBuilder.DropIndex(
                name: "IX_UserDevices_UserId_DeviceToken",
                table: "UserDevices");

            migrationBuilder.AddColumn<Guid>(
                name: "RegistrationId",
                table: "UserDevices",
                type: "uuid",
                nullable: false,
                // One distinct id per existing row, so the unique index below can be created
                defaultValueSql: "gen_random_uuid()");

            migrationBuilder.CreateIndex(
                name: "IX_UserDevices_DeviceToken",
                table: "UserDevices",
                column: "DeviceToken",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserDevices_RegistrationId",
                table: "UserDevices",
                column: "RegistrationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserDevices_UserId",
                table: "UserDevices",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UserDevices_DeviceToken",
                table: "UserDevices");

            migrationBuilder.DropIndex(
                name: "IX_UserDevices_RegistrationId",
                table: "UserDevices");

            migrationBuilder.DropIndex(
                name: "IX_UserDevices_UserId",
                table: "UserDevices");

            migrationBuilder.DropColumn(
                name: "RegistrationId",
                table: "UserDevices");

            migrationBuilder.CreateIndex(
                name: "IX_UserDevices_DeviceToken",
                table: "UserDevices",
                column: "DeviceToken");

            migrationBuilder.CreateIndex(
                name: "IX_UserDevices_UserId_DeviceToken",
                table: "UserDevices",
                columns: new[] { "UserId", "DeviceToken" },
                unique: true);
        }
    }
}
