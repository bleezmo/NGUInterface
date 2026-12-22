using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NumbersGoUp.Migrations.Sqlite
{
    /// <inheritdoc />
    public partial class AddAlmaSmaFits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AlmaSmaFits",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    BarMetricId = table.Column<long>(type: "INTEGER", nullable: false),
                    Symbol = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    BarDay = table.Column<DateTime>(type: "TEXT", nullable: false),
                    BarDayMilliseconds = table.Column<long>(type: "INTEGER", nullable: false),
                    C0 = table.Column<double>(type: "REAL", nullable: false),
                    C1 = table.Column<double>(type: "REAL", nullable: false),
                    C2 = table.Column<double>(type: "REAL", nullable: false),
                    C3 = table.Column<double>(type: "REAL", nullable: false),
                    C4 = table.Column<double>(type: "REAL", nullable: false),
                    RSquared = table.Column<double>(type: "REAL", nullable: false),
                    Cycle1Period = table.Column<double>(type: "REAL", nullable: true),
                    Cycle1Amplitude = table.Column<double>(type: "REAL", nullable: true),
                    Cycle1Position = table.Column<double>(type: "REAL", nullable: true),
                    Cycle2Period = table.Column<double>(type: "REAL", nullable: true),
                    Cycle2Amplitude = table.Column<double>(type: "REAL", nullable: true),
                    Cycle2Position = table.Column<double>(type: "REAL", nullable: true),
                    Cycle3Period = table.Column<double>(type: "REAL", nullable: true),
                    Cycle3Amplitude = table.Column<double>(type: "REAL", nullable: true),
                    Cycle3Position = table.Column<double>(type: "REAL", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AlmaSmaFits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AlmaSmaFits_BarMetrics_BarMetricId",
                        column: x => x.BarMetricId,
                        principalTable: "BarMetrics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AlmaSmaFits_BarMetricId",
                table: "AlmaSmaFits",
                column: "BarMetricId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AlmaSmaFits_Symbol_BarDayMilliseconds",
                table: "AlmaSmaFits",
                columns: new[] { "Symbol", "BarDayMilliseconds" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AlmaSmaFits");
        }
    }
}
