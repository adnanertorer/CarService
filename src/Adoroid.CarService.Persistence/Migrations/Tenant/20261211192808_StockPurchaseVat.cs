using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Adoroid.CarService.Persistence.Migrations.Tenant
{
    /// <inheritdoc />
    public partial class StockPurchaseVat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "VatAmount",
                table: "StockPurchases",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "VatIncluded",
                table: "StockPurchases",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "VatRate",
                table: "StockPurchases",
                type: "integer",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_StockPurchases_Vat",
                table: "StockPurchases",
                sql: "(\"VatRate\" IS NULL AND NOT \"VatIncluded\" AND \"VatAmount\" = 0)\nOR (\"VatRate\" IS NOT NULL AND \"VatRate\" IN (1, 10, 20)\n    AND \"VatAmount\" >= 0 AND \"VatAmount\" <= \"PackagePrice\" * \"PackageCount\")");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_StockPurchases_Vat",
                table: "StockPurchases");

            migrationBuilder.DropColumn(
                name: "VatAmount",
                table: "StockPurchases");

            migrationBuilder.DropColumn(
                name: "VatIncluded",
                table: "StockPurchases");

            migrationBuilder.DropColumn(
                name: "VatRate",
                table: "StockPurchases");
        }
    }
}
