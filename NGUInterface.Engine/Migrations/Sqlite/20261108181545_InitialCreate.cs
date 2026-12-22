using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NumbersGoUp.Migrations.Sqlite
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OrderHistories",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Symbol = table.Column<string>(type: "TEXT", nullable: true),
                    Side = table.Column<int>(type: "INTEGER", nullable: false),
                    AvgFillPrice = table.Column<double>(type: "REAL", nullable: false),
                    FillQty = table.Column<double>(type: "REAL", nullable: false),
                    TimeLocal = table.Column<DateTime>(type: "TEXT", nullable: false),
                    TimeLocalMilliseconds = table.Column<long>(type: "INTEGER", nullable: false),
                    NextBuy = table.Column<DateTime>(type: "TEXT", nullable: true),
                    NextSell = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ProfitLossPerc = table.Column<double>(type: "REAL", nullable: false),
                    Account = table.Column<string>(type: "TEXT", nullable: true),
                    BrokerOrderId = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderHistories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TickerBank",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Symbol = table.Column<string>(type: "TEXT", nullable: true),
                    Sector = table.Column<string>(type: "TEXT", nullable: true),
                    MarketCap = table.Column<double>(type: "REAL", nullable: false),
                    Earnings = table.Column<double>(type: "REAL", nullable: false),
                    EPS = table.Column<double>(type: "REAL", nullable: false),
                    PERatio = table.Column<double>(type: "REAL", nullable: false),
                    EVEarnings = table.Column<double>(type: "REAL", nullable: false),
                    CurrentRatio = table.Column<double>(type: "REAL", nullable: false),
                    DebtEquityRatio = table.Column<double>(type: "REAL", nullable: false),
                    DividendYield = table.Column<double>(type: "REAL", nullable: false),
                    DebtMinusCash = table.Column<double>(type: "REAL", nullable: false),
                    Growth = table.Column<double>(type: "REAL", nullable: false),
                    Shares = table.Column<double>(type: "REAL", nullable: false),
                    PriceChangeAvg = table.Column<double>(type: "REAL", nullable: false),
                    PerformanceVector = table.Column<double>(type: "REAL", nullable: false),
                    Country = table.Column<string>(type: "TEXT", nullable: true),
                    LastCalculatedPerformance = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastCalculatedPerformanceMillis = table.Column<long>(type: "INTEGER", nullable: true),
                    LastCalculatedFinancials = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastCalculatedFinancialsMillis = table.Column<long>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TickerBank", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Tickers",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Symbol = table.Column<string>(type: "TEXT", nullable: true),
                    Sector = table.Column<string>(type: "TEXT", nullable: true),
                    PerformanceVector = table.Column<double>(type: "REAL", nullable: false),
                    LastCalculated = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastCalculatedMillis = table.Column<long>(type: "INTEGER", nullable: false),
                    LastCalculatedPerformance = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastCalculatedPerformanceMillis = table.Column<long>(type: "INTEGER", nullable: true),
                    LastCalculatedAvgs = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastCalculatedAvgsMillis = table.Column<long>(type: "INTEGER", nullable: true),
                    SMASMAAvg = table.Column<double>(type: "REAL", nullable: false),
                    SMASMAStDev = table.Column<double>(type: "REAL", nullable: false),
                    SMA2SMAAvg = table.Column<double>(type: "REAL", nullable: false),
                    SMA2SMAStDev = table.Column<double>(type: "REAL", nullable: false),
                    AlmaSmaAvg = table.Column<double>(type: "REAL", nullable: false),
                    AlmaSmaStDev = table.Column<double>(type: "REAL", nullable: false),
                    ProfitLossAvg = table.Column<double>(type: "REAL", nullable: false),
                    ProfitLossStDev = table.Column<double>(type: "REAL", nullable: false),
                    Earnings = table.Column<double>(type: "REAL", nullable: false),
                    DividendYield = table.Column<double>(type: "REAL", nullable: false),
                    AlmaVelStDev = table.Column<double>(type: "REAL", nullable: false),
                    SMAVelStDev = table.Column<double>(type: "REAL", nullable: false),
                    WeekTrendAvg = table.Column<double>(type: "REAL", nullable: false),
                    WeekTrendStDev = table.Column<double>(type: "REAL", nullable: false),
                    WeekTrendVelStDev = table.Column<double>(type: "REAL", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tickers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HistoryBars",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Symbol = table.Column<string>(type: "TEXT", nullable: true),
                    OpenPrice = table.Column<double>(type: "REAL", nullable: false),
                    ClosePrice = table.Column<double>(type: "REAL", nullable: false),
                    HighPrice = table.Column<double>(type: "REAL", nullable: false),
                    LowPrice = table.Column<double>(type: "REAL", nullable: false),
                    Volume = table.Column<long>(type: "INTEGER", nullable: false),
                    BarDay = table.Column<DateTime>(type: "TEXT", nullable: false),
                    BarDayMilliseconds = table.Column<long>(type: "INTEGER", nullable: false),
                    TickerId = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HistoryBars", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HistoryBars_Tickers_TickerId",
                        column: x => x.TickerId,
                        principalTable: "Tickers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Orders",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    TickerId = table.Column<long>(type: "INTEGER", nullable: false),
                    Symbol = table.Column<string>(type: "TEXT", nullable: true),
                    TargetPrice = table.Column<double>(type: "REAL", nullable: false),
                    AppliedAmt = table.Column<double>(type: "REAL", nullable: false),
                    Side = table.Column<int>(type: "INTEGER", nullable: false),
                    TimeLocal = table.Column<DateTime>(type: "TEXT", nullable: false),
                    TimeLocalMilliseconds = table.Column<long>(type: "INTEGER", nullable: false),
                    Multiplier = table.Column<double>(type: "REAL", nullable: false),
                    Qty = table.Column<double>(type: "REAL", nullable: false),
                    DaysFromLastBuy = table.Column<int>(type: "INTEGER", nullable: false),
                    AvgEntryPrice = table.Column<double>(type: "REAL", nullable: false),
                    BrokerOrderId = table.Column<string>(type: "TEXT", nullable: true),
                    Account = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Orders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Orders_Tickers_TickerId",
                        column: x => x.TickerId,
                        principalTable: "Tickers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BarMetrics",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Symbol = table.Column<string>(type: "TEXT", nullable: true),
                    BarDay = table.Column<DateTime>(type: "TEXT", nullable: false),
                    BarDayMilliseconds = table.Column<long>(type: "INTEGER", nullable: false),
                    HistoryBarId = table.Column<long>(type: "INTEGER", nullable: false),
                    AlmaSMA = table.Column<double>(type: "REAL", nullable: false),
                    SMASMA = table.Column<double>(type: "REAL", nullable: false),
                    SMA2SMA = table.Column<double>(type: "REAL", nullable: false),
                    ProfitLossPerc = table.Column<double>(type: "REAL", nullable: false),
                    WeekTrend = table.Column<double>(type: "REAL", nullable: false),
                    VolAlmaSMA = table.Column<double>(type: "REAL", nullable: false),
                    VolatilitySMA = table.Column<double>(type: "REAL", nullable: false),
                    Volatility = table.Column<double>(type: "REAL", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BarMetrics", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BarMetrics_HistoryBars_HistoryBarId",
                        column: x => x.HistoryBarId,
                        principalTable: "HistoryBars",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BarMetrics_BarDayMilliseconds",
                table: "BarMetrics",
                column: "BarDayMilliseconds");

            migrationBuilder.CreateIndex(
                name: "IX_BarMetrics_HistoryBarId",
                table: "BarMetrics",
                column: "HistoryBarId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BarMetrics_Symbol",
                table: "BarMetrics",
                column: "Symbol");

            migrationBuilder.CreateIndex(
                name: "IX_HistoryBars_BarDayMilliseconds",
                table: "HistoryBars",
                column: "BarDayMilliseconds");

            migrationBuilder.CreateIndex(
                name: "IX_HistoryBars_Symbol",
                table: "HistoryBars",
                column: "Symbol");

            migrationBuilder.CreateIndex(
                name: "IX_HistoryBars_TickerId",
                table: "HistoryBars",
                column: "TickerId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderHistories_Symbol",
                table: "OrderHistories",
                column: "Symbol");

            migrationBuilder.CreateIndex(
                name: "IX_OrderHistories_TimeLocalMilliseconds",
                table: "OrderHistories",
                column: "TimeLocalMilliseconds");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_Symbol",
                table: "Orders",
                column: "Symbol");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_TickerId",
                table: "Orders",
                column: "TickerId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_TimeLocalMilliseconds",
                table: "Orders",
                column: "TimeLocalMilliseconds");

            migrationBuilder.CreateIndex(
                name: "IX_TickerBank_LastCalculatedFinancialsMillis",
                table: "TickerBank",
                column: "LastCalculatedFinancialsMillis");

            migrationBuilder.CreateIndex(
                name: "IX_TickerBank_LastCalculatedPerformanceMillis",
                table: "TickerBank",
                column: "LastCalculatedPerformanceMillis");

            migrationBuilder.CreateIndex(
                name: "IX_TickerBank_PerformanceVector",
                table: "TickerBank",
                column: "PerformanceVector");

            migrationBuilder.CreateIndex(
                name: "IX_TickerBank_Symbol",
                table: "TickerBank",
                column: "Symbol",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tickers_PerformanceVector",
                table: "Tickers",
                column: "PerformanceVector");

            migrationBuilder.CreateIndex(
                name: "IX_Tickers_Symbol",
                table: "Tickers",
                column: "Symbol",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BarMetrics");

            migrationBuilder.DropTable(
                name: "OrderHistories");

            migrationBuilder.DropTable(
                name: "Orders");

            migrationBuilder.DropTable(
                name: "TickerBank");

            migrationBuilder.DropTable(
                name: "HistoryBars");

            migrationBuilder.DropTable(
                name: "Tickers");
        }
    }
}
