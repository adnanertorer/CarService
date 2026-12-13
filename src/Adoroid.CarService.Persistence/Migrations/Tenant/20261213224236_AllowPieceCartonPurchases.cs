using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Adoroid.CarService.Persistence.Migrations.Tenant
{
    /// <inheritdoc />
    public partial class AllowPieceCartonPurchases : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_StockPurchases_Cartons",
                table: "StockPurchases");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StockPurchases_Cartons",
                table: "StockPurchases",
                sql: "\"BoxesPerCarton\" IS NULL OR ((\"Unit\" = 'litre' OR (\"Unit\" = 'adet' AND \"PackageLitres\" = 1)) AND \"BoxesPerCarton\" > 0 AND \"PackageCount\" % NULLIF(\"BoxesPerCarton\", 0) = 0)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_StockPurchases_Cartons",
                table: "StockPurchases");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StockPurchases_Cartons",
                table: "StockPurchases",
                sql: "\"BoxesPerCarton\" IS NULL OR (\"Unit\" = 'litre' AND \"BoxesPerCarton\" > 0\r\n    AND \"PackageCount\" % NULLIF(\"BoxesPerCarton\", 0) = 0)");
        }
    }
}
