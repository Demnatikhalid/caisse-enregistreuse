using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MercaPOS.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Phase2XZReports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CashClosureReports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ReportNumber = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    PeriodStartUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    PeriodEndUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ClosedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ClosedByUserId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ClosedByUsername = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    SalesCount = table.Column<int>(type: "INTEGER", nullable: false),
                    CancelledCount = table.Column<int>(type: "INTEGER", nullable: false),
                    RefundedCount = table.Column<int>(type: "INTEGER", nullable: false),
                    GrossSalesTotal = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    TotalDiscount = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    TotalTax = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    NetSalesTotal = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    CashTotal = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    CardTotal = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    OtherTotal = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    OpeningFloat = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    DeclaredCash = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    CashDifference = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    Notes = table.Column<string>(type: "TEXT", maxLength: 400, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CashClosureReports", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CashClosureReports_ClosedAtUtc",
                table: "CashClosureReports",
                column: "ClosedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_CashClosureReports_ReportNumber",
                table: "CashClosureReports",
                column: "ReportNumber",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CashClosureReports");
        }
    }
}
