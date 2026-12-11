using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Adoroid.CarService.Persistence.Migrations.Tenant
{
    /// <inheritdoc />
    public partial class StockPricingAndServiceMaterials : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "StockItemId",
                table: "SubServices",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "StockQuantity",
                table: "SubServices",
                type: "numeric(15,3)",
                precision: 15,
                scale: 3,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "StockSaleUnitPrice",
                table: "SubServices",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StockUnit",
                table: "SubServices",
                type: "character varying(12)",
                maxLength: 12,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsSellable",
                table: "StockItems",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "PurchaseUnitPrice",
                table: "StockItems",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SaleUnitPrice",
                table: "StockItems",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SupplierId",
                table: "StockItems",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_StockItems_TenantId_Id",
                table: "StockItems",
                columns: new[] { "TenantId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_SubServices_TenantId_StockItemId",
                table: "SubServices",
                columns: new[] { "TenantId", "StockItemId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockItems_SupplierId",
                table: "StockItems",
                column: "SupplierId");

            migrationBuilder.AddForeignKey(
                name: "FK_StockItems_Suppliers_SupplierId",
                table: "StockItems",
                column: "SupplierId",
                principalTable: "Suppliers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_SubServices_StockItems_TenantId_StockItemId",
                table: "SubServices",
                columns: new[] { "TenantId", "StockItemId" },
                principalTable: "StockItems",
                principalColumns: new[] { "TenantId", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StockItems_Suppliers_SupplierId",
                table: "StockItems");

            migrationBuilder.DropForeignKey(
                name: "FK_SubServices_StockItems_TenantId_StockItemId",
                table: "SubServices");

            migrationBuilder.DropIndex(
                name: "IX_SubServices_TenantId_StockItemId",
                table: "SubServices");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_StockItems_TenantId_Id",
                table: "StockItems");

            migrationBuilder.DropIndex(
                name: "IX_StockItems_SupplierId",
                table: "StockItems");

            migrationBuilder.DropColumn(
                name: "StockItemId",
                table: "SubServices");

            migrationBuilder.DropColumn(
                name: "StockQuantity",
                table: "SubServices");

            migrationBuilder.DropColumn(
                name: "StockSaleUnitPrice",
                table: "SubServices");

            migrationBuilder.DropColumn(
                name: "StockUnit",
                table: "SubServices");

            migrationBuilder.DropColumn(
                name: "IsSellable",
                table: "StockItems");

            migrationBuilder.DropColumn(
                name: "PurchaseUnitPrice",
                table: "StockItems");

            migrationBuilder.DropColumn(
                name: "SaleUnitPrice",
                table: "StockItems");

            migrationBuilder.DropColumn(
                name: "SupplierId",
                table: "StockItems");
        }
    }
}
