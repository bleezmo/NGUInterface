using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NumbersGoUp.Migrations.Sqlite
{
    /// <inheritdoc />
    public partial class AddOffListHoldings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OffListHoldings",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Symbol = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    Days = table.Column<int>(type: "INTEGER", nullable: false),
                    LastDay = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OffListHoldings", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OffListHoldings_Symbol",
                table: "OffListHoldings",
                column: "Symbol",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OffListHoldings");
        }
    }
}
