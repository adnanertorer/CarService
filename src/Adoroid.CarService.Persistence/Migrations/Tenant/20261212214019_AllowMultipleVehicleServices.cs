using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Adoroid.CarService.Persistence.Migrations.Tenant
{
    /// <inheritdoc />
    public partial class AllowMultipleVehicleServices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MainServices_VehicleId_TenantId",
                table: "MainServices");

            migrationBuilder.CreateIndex(
                name: "IX_MainServices_VehicleId_TenantId",
                table: "MainServices",
                columns: new[] { "VehicleId", "TenantId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MainServices_VehicleId_TenantId",
                table: "MainServices");

            migrationBuilder.CreateIndex(
                name: "IX_MainServices_VehicleId_TenantId",
                table: "MainServices",
                columns: new[] { "VehicleId", "TenantId" },
                unique: true);
        }
    }
}
