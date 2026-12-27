using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Adoroid.CarService.Persistence.Migrations.Tenant
{
    /// <inheritdoc />
    public partial class HashedOneTimeCodes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Pending plain-text codes can't be turned into hashes; users simply request a new code.
            migrationBuilder.Sql("UPDATE \"Users\" SET \"OtpCode\" = NULL;");

            migrationBuilder.RenameColumn(
                name: "OtpCode",
                table: "Users",
                newName: "OtpCodeHash");

            migrationBuilder.AlterColumn<string>(
                name: "OtpCodeHash",
                table: "Users",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(6)",
                oldMaxLength: 6,
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OtpAttemptCount",
                table: "Users",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "OtpExpiresAt",
                table: "Users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OtpPurpose",
                table: "Users",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OtpAttemptCount",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "OtpExpiresAt",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "OtpPurpose",
                table: "Users");

            migrationBuilder.Sql("UPDATE \"Users\" SET \"OtpCodeHash\" = NULL;");

            migrationBuilder.AlterColumn<string>(
                name: "OtpCodeHash",
                table: "Users",
                type: "character varying(6)",
                maxLength: 6,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(128)",
                oldMaxLength: 128,
                oldNullable: true);

            migrationBuilder.RenameColumn(
                name: "OtpCodeHash",
                table: "Users",
                newName: "OtpCode");
        }
    }
}
