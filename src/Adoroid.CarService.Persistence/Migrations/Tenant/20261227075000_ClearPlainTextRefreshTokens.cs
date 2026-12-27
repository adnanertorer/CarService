using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Adoroid.CarService.Persistence.Migrations.Tenant
{
    /// <inheritdoc />
    public partial class ClearPlainTextRefreshTokens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Refresh tokens are now stored as SHA-256 hashes. Existing plain-text tokens are removed;
            // affected users sign in again once their access token expires.
            migrationBuilder.Sql("UPDATE \"Users\" SET \"RefreshToken\" = NULL, \"RefreshTokenExpr\" = NULL;");
            migrationBuilder.Sql("UPDATE \"MobileUsers\" SET \"RefreshToken\" = NULL, \"RefreshTokenExpr\" = NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Deleted tokens can't be restored.
        }
    }
}
