using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinanceManager.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261231171354_AddManualCurrencyExchangeRates : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ManualCurrencyExchangeRates",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                OwnerUserId = table.Column<Guid>(type: "TEXT", nullable: false),
                CurrencyCode = table.Column<string>(type: "TEXT", maxLength: 8, nullable: false),
                Date = table.Column<DateTime>(type: "TEXT", nullable: false),
                RatePerEur = table.Column<decimal>(type: "TEXT", precision: 18, scale: 6, nullable: false),
                CreatedUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                ModifiedUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ManualCurrencyExchangeRates", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ManualCurrencyExchangeRates_OwnerUserId_CurrencyCode_Date",
            table: "ManualCurrencyExchangeRates",
            columns: new[] { "OwnerUserId", "CurrencyCode", "Date" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ManualCurrencyExchangeRates");
    }
}
