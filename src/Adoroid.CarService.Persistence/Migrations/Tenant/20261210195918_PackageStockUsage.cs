using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Adoroid.CarService.Persistence.Migrations.Tenant
{
    /// <inheritdoc />
    public partial class PackageStockUsage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "StockPurchaseCost",
                table: "SubServices",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "SubServices",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<bool>(
                name: "TracksPackages",
                table: "StockItems",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "MainServices",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_SubServices_TenantId_Id",
                table: "SubServices",
                columns: new[] { "TenantId", "Id" });

            migrationBuilder.CreateTable(
                name: "StockPurchases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StockItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    SupplierId = table.Column<Guid>(type: "uuid", nullable: false),
                    PackageLitres = table.Column<decimal>(type: "numeric(15,3)", precision: 15, scale: 3, nullable: false),
                    PackageCount = table.Column<int>(type: "integer", nullable: false),
                    PackagePrice = table.Column<decimal>(type: "numeric(21,5)", precision: 21, scale: 5, nullable: false),
                    RemainingLitres = table.Column<decimal>(type: "numeric(15,3)", precision: 15, scale: 3, nullable: false),
                    OpeningBalance = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockPurchases", x => x.Id);
                    table.UniqueConstraint("AK_StockPurchases_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_StockPurchases_Amounts", "\"PackageLitres\" > 0 AND \"PackageCount\" > 0 AND \"PackagePrice\" >= 0 AND \"RemainingLitres\" >= 0 AND \"RemainingLitres\" <= \"PackageLitres\" * \"PackageCount\"");
                    table.ForeignKey(
                        name: "FK_StockPurchases_StockItems_TenantId_StockItemId",
                        columns: x => new { x.TenantId, x.StockItemId },
                        principalTable: "StockItems",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockPurchases_Suppliers_SupplierId",
                        column: x => x.SupplierId,
                        principalTable: "Suppliers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockConsumptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SubServiceId = table.Column<Guid>(type: "uuid", nullable: false),
                    StockPurchaseId = table.Column<Guid>(type: "uuid", nullable: false),
                    Litres = table.Column<decimal>(type: "numeric(15,3)", precision: 15, scale: 3, nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockConsumptions", x => x.Id);
                    table.CheckConstraint("CK_StockConsumptions_Litres", "\"Litres\" > 0");
                    table.ForeignKey(
                        name: "FK_StockConsumptions_StockPurchases_TenantId_StockPurchaseId",
                        columns: x => new { x.TenantId, x.StockPurchaseId },
                        principalTable: "StockPurchases",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockConsumptions_SubServices_TenantId_SubServiceId",
                        columns: x => new { x.TenantId, x.SubServiceId },
                        principalTable: "SubServices",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StockConsumptions_TenantId_StockPurchaseId",
                table: "StockConsumptions",
                columns: new[] { "TenantId", "StockPurchaseId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockConsumptions_TenantId_SubServiceId",
                table: "StockConsumptions",
                columns: new[] { "TenantId", "SubServiceId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockPurchases_SupplierId",
                table: "StockPurchases",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_StockPurchases_TenantId_StockItemId",
                table: "StockPurchases",
                columns: new[] { "TenantId", "StockItemId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StockConsumptions");

            migrationBuilder.DropTable(
                name: "StockPurchases");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_SubServices_TenantId_Id",
                table: "SubServices");

            migrationBuilder.DropColumn(
                name: "StockPurchaseCost",
                table: "SubServices");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "SubServices");

            migrationBuilder.DropColumn(
                name: "TracksPackages",
                table: "StockItems");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "MainServices");
        }
    }
}
