using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinanceManager.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261228233706_AddAccountReconciliation : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AccountReconciliationBootstraps",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false),
                CompletedUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                RunCount = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AccountReconciliationBootstraps", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "AccountReconciliationRuns",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                OwnerUserId = table.Column<Guid>(type: "TEXT", nullable: false),
                Status = table.Column<short>(type: "INTEGER", nullable: false),
                AttemptCount = table.Column<int>(type: "INTEGER", nullable: false),
                RestoreStartedUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                StartedUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                FinishedUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                AccountCount = table.Column<int>(type: "INTEGER", nullable: false),
                BalanceDeviationCount = table.Column<int>(type: "INTEGER", nullable: false),
                AggregateDeviationCount = table.Column<int>(type: "INTEGER", nullable: false),
                UnresolvedAccountCount = table.Column<int>(type: "INTEGER", nullable: false),
                LastErrorCode = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                NotifiedUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                CreatedUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                ModifiedUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AccountReconciliationRuns", x => x.Id);
                table.ForeignKey(
                    name: "FK_AccountReconciliationRuns_AspNetUsers_OwnerUserId",
                    column: x => x.OwnerUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AccountReconciliationEntries",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                OwnerUserId = table.Column<Guid>(type: "TEXT", nullable: false),
                RunId = table.Column<Guid>(type: "TEXT", nullable: false),
                AccountId = table.Column<Guid>(type: "TEXT", nullable: false),
                AccountName = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                PreviousBalance = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: true),
                PreviousBalanceRaw = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                NewBalance = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: true),
                Difference = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: true),
                WrongAggregateCount = table.Column<int>(type: "INTEGER", nullable: false),
                MissingAggregateCount = table.Column<int>(type: "INTEGER", nullable: false),
                SurplusAggregateCount = table.Column<int>(type: "INTEGER", nullable: false),
                UnreadableAggregateCount = table.Column<int>(type: "INTEGER", nullable: false),
                LargestAggregateDifference = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: true),
                BaselineSource = table.Column<short>(type: "INTEGER", nullable: false),
                Status = table.Column<short>(type: "INTEGER", nullable: false),
                CapturedUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                CorrectedUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                AppliedBalanceDelta = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: true),
                CreatedUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                ModifiedUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AccountReconciliationEntries", x => x.Id);
                table.ForeignKey(
                    name: "FK_AccountReconciliationEntries_AccountReconciliationRuns_RunId",
                    column: x => x.RunId,
                    principalTable: "AccountReconciliationRuns",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AccountReconciliationAggregateEntries",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                OwnerUserId = table.Column<Guid>(type: "TEXT", nullable: false),
                EntryId = table.Column<Guid>(type: "TEXT", nullable: false),
                DateKind = table.Column<int>(type: "INTEGER", nullable: true),
                Period = table.Column<int>(type: "INTEGER", nullable: true),
                PeriodStart = table.Column<DateTime>(type: "TEXT", nullable: true),
                Kind = table.Column<short>(type: "INTEGER", nullable: false),
                PreviousAmount = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: true),
                RawValue = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                NewAmount = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: true),
                Difference = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: true),
                CreatedUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                ModifiedUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AccountReconciliationAggregateEntries", x => x.Id);
                table.ForeignKey(
                    name: "FK_AccountReconciliationAggregateEntries_AccountReconciliationEntries_EntryId",
                    column: x => x.EntryId,
                    principalTable: "AccountReconciliationEntries",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.InsertData(
            table: "AccountReconciliationBootstraps",
            columns: new[] { "Id", "CompletedUtc", "RunCount" },
            values: new object[] { 1, null, 0 });

        migrationBuilder.CreateIndex(
            name: "IX_AccountReconciliationAggregateEntries_EntryId_DateKind_Period_PeriodStart",
            table: "AccountReconciliationAggregateEntries",
            columns: new[] { "EntryId", "DateKind", "Period", "PeriodStart" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_AccountReconciliationEntries_RunId_AccountId",
            table: "AccountReconciliationEntries",
            columns: new[] { "RunId", "AccountId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_AccountReconciliationRuns_OwnerUserId",
            table: "AccountReconciliationRuns",
            column: "OwnerUserId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AccountReconciliationAggregateEntries");

        migrationBuilder.DropTable(
            name: "AccountReconciliationBootstraps");

        migrationBuilder.DropTable(
            name: "AccountReconciliationEntries");

        migrationBuilder.DropTable(
            name: "AccountReconciliationRuns");
    }
}
