using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NumbersGoUp.Migrations.Sqlite
{
    /// <inheritdoc />
    public partial class AddOptionSpreads : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OptionSpreads",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Symbol = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    SnapshotDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ExpirationDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    DaysToExpiration = table.Column<int>(type: "INTEGER", nullable: false),
                    PutCall = table.Column<string>(type: "TEXT", maxLength: 4, nullable: false),
                    StrikePrice = table.Column<double>(type: "REAL", nullable: false),
                    OptionSymbol = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    Bid = table.Column<double>(type: "REAL", nullable: false),
                    Ask = table.Column<double>(type: "REAL", nullable: false),
                    Spread = table.Column<double>(type: "REAL", nullable: false),
                    SpreadPercent = table.Column<double>(type: "REAL", nullable: true),
                    Mark = table.Column<double>(type: "REAL", nullable: false),
                    BidSize = table.Column<long>(type: "INTEGER", nullable: false),
                    AskSize = table.Column<long>(type: "INTEGER", nullable: false),
                    TotalVolume = table.Column<long>(type: "INTEGER", nullable: false),
                    OpenInterest = table.Column<long>(type: "INTEGER", nullable: false),
                    ImpliedVolatility = table.Column<double>(type: "REAL", nullable: true),
                    UnderlyingPrice = table.Column<double>(type: "REAL", nullable: false),
                    QuoteTime = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OptionSpreads", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OptionSpreads_SnapshotDate",
                table: "OptionSpreads",
                column: "SnapshotDate");

            migrationBuilder.CreateIndex(
                name: "IX_OptionSpreads_Symbol_SnapshotDate_OptionSymbol",
                table: "OptionSpreads",
                columns: new[] { "Symbol", "SnapshotDate", "OptionSymbol" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OptionSpreads");
        }
    }
}
