using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Adoroid.CarService.Persistence.Migrations.Tenant
{
    /// <inheritdoc />
    public partial class StockPurchaseCartons : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_StockPurchases_Vat",
                table: "StockPurchases");

            migrationBuilder.AddColumn<int>(
                name: "BoxesPerCarton",
                table: "StockPurchases",
                type: "integer",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_StockPurchases_Cartons",
                table: "StockPurchases",
                sql: "\"BoxesPerCarton\" IS NULL OR (\"Unit\" = 'litre' AND \"BoxesPerCarton\" > 0\r\n    AND \"PackageCount\" % NULLIF(\"BoxesPerCarton\", 0) = 0)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StockPurchases_Vat",
                table: "StockPurchases",
                sql: "(\"VatRate\" IS NULL AND NOT \"VatIncluded\" AND \"VatAmount\" = 0)\r\nOR (\"VatRate\" IS NOT NULL AND \"VatRate\" IN (1, 10, 20)\r\n    AND \"VatAmount\" >= 0 AND \"VatAmount\" <= \"PackagePrice\" * (\"PackageCount\" / COALESCE(NULLIF(\"BoxesPerCarton\", 0), 1)))");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM "StockPurchases" WHERE "BoxesPerCarton" IS NOT NULL) THEN
                        RAISE EXCEPTION 'Cannot roll back carton pricing while carton purchases exist.';
                    END IF;
                END
                $$;
                """);

            migrationBuilder.DropCheckConstraint(
                name: "CK_StockPurchases_Cartons",
                table: "StockPurchases");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StockPurchases_Vat",
                table: "StockPurchases");

            migrationBuilder.DropColumn(
                name: "BoxesPerCarton",
                table: "StockPurchases");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StockPurchases_Vat",
                table: "StockPurchases",
                sql: "(\"VatRate\" IS NULL AND NOT \"VatIncluded\" AND \"VatAmount\" = 0)\r\nOR (\"VatRate\" IS NOT NULL AND \"VatRate\" IN (1, 10, 20)\r\n    AND \"VatAmount\" >= 0 AND \"VatAmount\" <= \"PackagePrice\" * \"PackageCount\")");
        }
    }
}
