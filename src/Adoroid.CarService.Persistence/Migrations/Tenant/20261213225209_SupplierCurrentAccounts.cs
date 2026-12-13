using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Adoroid.CarService.Persistence.Migrations.Tenant
{
    /// <inheritdoc />
    public partial class SupplierCurrentAccounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "StockReturnId",
                table: "CashEntries",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferenceNumber",
                table: "AccountingTransactions",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_StockReturns_TenantId_Id",
                table: "StockReturns",
                columns: new[] { "TenantId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_CashEntries_TenantId_StockReturnId",
                table: "CashEntries",
                columns: new[] { "TenantId", "StockReturnId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AccountingTransactions_TenantId_TransactionType_ReferenceNu~",
                table: "AccountingTransactions",
                columns: new[] { "TenantId", "TransactionType", "ReferenceNumber" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_CashEntries_StockReturns_TenantId_StockReturnId",
                table: "CashEntries",
                columns: new[] { "TenantId", "StockReturnId" },
                principalTable: "StockReturns",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql("""
                WITH purchases AS (
                    SELECT p.*,
                        'MAL-' || replace(p."Id"::text, '-', '') AS reference_no,
                        p."PackagePrice" * (p."PackageCount" / COALESCE(p."BoxesPerCarton", 1))
                            + CASE WHEN p."VatIncluded" THEN 0 ELSE p."VatAmount" END AS total
                    FROM "StockPurchases" p
                    JOIN "Suppliers" s ON s."Id" = p."SupplierId" AND s."TenantId" = p."TenantId"
                    WHERE NOT p."OpeningBalance" AND NOT p."IsDeleted"
                ),
                movements AS (
                    SELECT p."TenantId", p."SupplierId", p."CreatedBy", p."CreatedAt",
                        COALESCE(p."InvoiceDate"::timestamp AT TIME ZONE 'Europe/Istanbul', p."CreatedAt") AS transaction_date,
                        4 AS kind, p.reference_no, 0::numeric AS debt, p.total AS claim, NULL::uuid AS cash_id, NULL::text AS note
                    FROM purchases p
                    UNION ALL
                    SELECT p."TenantId", p."SupplierId", c."CreatedBy", c."CreatedAt", c."OccurredAt",
                        5, p.reference_no, c."Amount", 0, c."Id", left(c."Description", 250)
                    FROM purchases p
                    JOIN "CashEntries" c ON c."TenantId" = p."TenantId" AND c."StockPurchaseId" = p."Id"
                    WHERE c."Kind" = 1 AND NOT c."IsDeleted"
                    UNION ALL
                    SELECT p."TenantId", p."SupplierId", r."CreatedBy", r."CreatedAt", r."CreatedAt",
                        6, 'IADE-' || replace(r."Id"::text, '-', ''), r."NetAmount" + r."VatAmount", 0, NULL::uuid, r."Note"
                    FROM purchases p
                    JOIN "StockReturns" r ON r."TenantId" = p."TenantId" AND r."StockPurchaseId" = p."Id"
                    WHERE NOT r."IsDeleted"
                ),
                numbered_moves AS MATERIALIZED (
                    SELECT m.*, gen_random_uuid() AS movement_id,
                        SUM(debt - claim) OVER (PARTITION BY "TenantId", "SupplierId"
                            ORDER BY transaction_date, kind, reference_no ROWS UNBOUNDED PRECEDING) AS balance
                    FROM movements m
                ),
                inserted AS (
                    INSERT INTO "AccountingTransactions" ("Id", "TenantId", "AccountOwnerId", "AccountOwnerType",
                        "TransactionType", "ReferenceNumber", "TransactionDate", "Debt", "Claim", "Balance", "Description",
                        "CreatedAt", "CreatedBy", "IsDeleted", "DeletedBy", "UpdatedBy")
                    SELECT movement_id, "TenantId", "SupplierId", 3, kind, reference_no, transaction_date,
                        debt, claim, balance, note, "CreatedAt", "CreatedBy", FALSE,
                        '00000000-0000-0000-0000-000000000000'::uuid, '00000000-0000-0000-0000-000000000000'::uuid
                    FROM numbered_moves
                    RETURNING "Id"
                )
                UPDATE "CashEntries" c
                SET "AccountingTransactionId" = m.movement_id
                FROM numbered_moves m
                JOIN inserted i ON i."Id" = m.movement_id
                WHERE c."Id" = m.cash_id AND c."TenantId" = m."TenantId" AND c."AccountingTransactionId" IS NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM "CashEntries" WHERE "StockReturnId" IS NOT NULL) THEN
                        RAISE EXCEPTION 'Cannot roll back supplier accounts after stock return refunds have been posted.';
                    END IF;
                END
                $$;

                UPDATE "CashEntries" c SET "AccountingTransactionId" = NULL
                FROM "AccountingTransactions" a
                WHERE c."AccountingTransactionId" = a."Id" AND c."TenantId" = a."TenantId"
                    AND a."AccountOwnerType" = 3 AND a."TransactionType" = 5 AND a."ReferenceNumber" IS NOT NULL;

                DELETE FROM "AccountingTransactions"
                WHERE "AccountOwnerType" = 3 AND "TransactionType" IN (4, 5, 6, 7) AND "ReferenceNumber" IS NOT NULL;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_CashEntries_StockReturns_TenantId_StockReturnId",
                table: "CashEntries");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_StockReturns_TenantId_Id",
                table: "StockReturns");

            migrationBuilder.DropIndex(
                name: "IX_CashEntries_TenantId_StockReturnId",
                table: "CashEntries");

            migrationBuilder.DropIndex(
                name: "IX_AccountingTransactions_TenantId_TransactionType_ReferenceNu~",
                table: "AccountingTransactions");

            migrationBuilder.DropColumn(
                name: "StockReturnId",
                table: "CashEntries");

            migrationBuilder.DropColumn(
                name: "ReferenceNumber",
                table: "AccountingTransactions");
        }
    }
}
