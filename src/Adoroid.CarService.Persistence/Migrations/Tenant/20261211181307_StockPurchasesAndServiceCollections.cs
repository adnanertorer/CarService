using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Adoroid.CarService.Persistence.Migrations.Tenant
{
    /// <inheritdoc />
    public partial class StockPurchasesAndServiceCollections : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Unit",
                table: "StockPurchases",
                type: "character varying(12)",
                maxLength: 12,
                nullable: false,
                defaultValue: "litre");

            migrationBuilder.AddColumn<int>(
                name: "Kind",
                table: "CashEntries",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "MainServiceId",
                table: "CashEntries",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "StockPurchaseId",
                table: "CashEntries",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CashEntries_MainServiceId",
                table: "CashEntries",
                column: "MainServiceId");

            migrationBuilder.CreateIndex(
                name: "IX_CashEntries_StockPurchaseId",
                table: "CashEntries",
                column: "StockPurchaseId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CashEntries_TenantId_StockPurchaseId",
                table: "CashEntries",
                columns: new[] { "TenantId", "StockPurchaseId" });

            migrationBuilder.AddForeignKey(
                name: "FK_CashEntries_MainServices_MainServiceId",
                table: "CashEntries",
                column: "MainServiceId",
                principalTable: "MainServices",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CashEntries_StockPurchases_TenantId_StockPurchaseId",
                table: "CashEntries",
                columns: new[] { "TenantId", "StockPurchaseId" },
                principalTable: "StockPurchases",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CashEntries_MainServices_MainServiceId",
                table: "CashEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_CashEntries_StockPurchases_TenantId_StockPurchaseId",
                table: "CashEntries");

            migrationBuilder.DropIndex(
                name: "IX_CashEntries_MainServiceId",
                table: "CashEntries");

            migrationBuilder.DropIndex(
                name: "IX_CashEntries_StockPurchaseId",
                table: "CashEntries");

            migrationBuilder.DropIndex(
                name: "IX_CashEntries_TenantId_StockPurchaseId",
                table: "CashEntries");

            migrationBuilder.DropColumn(
                name: "Unit",
                table: "StockPurchases");

            migrationBuilder.DropColumn(
                name: "Kind",
                table: "CashEntries");

            migrationBuilder.DropColumn(
                name: "MainServiceId",
                table: "CashEntries");

            migrationBuilder.DropColumn(
                name: "StockPurchaseId",
                table: "CashEntries");
        }
    }
}
