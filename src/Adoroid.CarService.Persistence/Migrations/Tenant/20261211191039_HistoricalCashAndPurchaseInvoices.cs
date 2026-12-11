using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Adoroid.CarService.Persistence.Migrations.Tenant
{
    /// <inheritdoc />
    public partial class HistoricalCashAndPurchaseInvoices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AccountingTransactions_TenantId",
                table: "AccountingTransactions");

            migrationBuilder.AddColumn<DateOnly>(
                name: "InvoiceDate",
                table: "StockPurchases",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InvoiceItemName",
                table: "StockPurchases",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InvoiceSupplierName",
                table: "StockPurchases",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SupplierInvoiceNumber",
                table: "StockPurchases",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE "StockPurchases" AS purchase
                SET "InvoiceDate" = (purchase."CreatedAt" AT TIME ZONE 'Europe/Istanbul')::date,
                    "InvoiceItemName" = item."Name",
                    "InvoiceSupplierName" = supplier."Name"
                FROM "StockItems" AS item, "Suppliers" AS supplier
                WHERE NOT purchase."OpeningBalance"
                    AND item."Id" = purchase."StockItemId" AND item."TenantId" = purchase."TenantId"
                    AND supplier."Id" = purchase."SupplierId" AND supplier."TenantId" = purchase."TenantId";
                """);

            migrationBuilder.AddColumn<Guid>(
                name: "AccountingTransactionId",
                table: "CashEntries",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_AccountingTransactions_TenantId_Id",
                table: "AccountingTransactions",
                columns: new[] { "TenantId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_CashEntries_TenantId_AccountingTransactionId",
                table: "CashEntries",
                columns: new[] { "TenantId", "AccountingTransactionId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_CashEntries_AccountingTransactions_TenantId_AccountingTrans~",
                table: "CashEntries",
                columns: new[] { "TenantId", "AccountingTransactionId" },
                principalTable: "AccountingTransactions",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CashEntries_AccountingTransactions_TenantId_AccountingTrans~",
                table: "CashEntries");

            migrationBuilder.DropIndex(
                name: "IX_CashEntries_TenantId_AccountingTransactionId",
                table: "CashEntries");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_AccountingTransactions_TenantId_Id",
                table: "AccountingTransactions");

            migrationBuilder.DropColumn(
                name: "InvoiceDate",
                table: "StockPurchases");

            migrationBuilder.DropColumn(
                name: "InvoiceItemName",
                table: "StockPurchases");

            migrationBuilder.DropColumn(
                name: "InvoiceSupplierName",
                table: "StockPurchases");

            migrationBuilder.DropColumn(
                name: "SupplierInvoiceNumber",
                table: "StockPurchases");

            migrationBuilder.DropColumn(
                name: "AccountingTransactionId",
                table: "CashEntries");

            migrationBuilder.CreateIndex(
                name: "IX_AccountingTransactions_TenantId",
                table: "AccountingTransactions",
                column: "TenantId");
        }
    }
}
