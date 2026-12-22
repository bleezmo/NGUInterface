using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NumbersGoUp.Migrations.Sqlite
{
    /// <inheritdoc />
    public partial class AlmaSmaFitsLegendre : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "C4",
                table: "AlmaSmaFits",
                newName: "L4");

            migrationBuilder.RenameColumn(
                name: "C3",
                table: "AlmaSmaFits",
                newName: "L3");

            migrationBuilder.RenameColumn(
                name: "C2",
                table: "AlmaSmaFits",
                newName: "L2");

            migrationBuilder.RenameColumn(
                name: "C1",
                table: "AlmaSmaFits",
                newName: "L1");

            migrationBuilder.RenameColumn(
                name: "C0",
                table: "AlmaSmaFits",
                newName: "L0");

            migrationBuilder.AddColumn<double>(
                name: "Fitted",
                table: "AlmaSmaFits",
                type: "REAL",
                nullable: false,
                defaultValue: 0.0);

            // Existing rows hold power-basis coefficients; remove them so the next run refits every bar in the Legendre basis.
            migrationBuilder.Sql("DELETE FROM AlmaSmaFits");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Rows hold Legendre coefficients; remove them so the older code refits them in its own basis.
            migrationBuilder.Sql("DELETE FROM AlmaSmaFits");

            migrationBuilder.DropColumn(
                name: "Fitted",
                table: "AlmaSmaFits");

            migrationBuilder.RenameColumn(
                name: "L4",
                table: "AlmaSmaFits",
                newName: "C4");

            migrationBuilder.RenameColumn(
                name: "L3",
                table: "AlmaSmaFits",
                newName: "C3");

            migrationBuilder.RenameColumn(
                name: "L2",
                table: "AlmaSmaFits",
                newName: "C2");

            migrationBuilder.RenameColumn(
                name: "L1",
                table: "AlmaSmaFits",
                newName: "C1");

            migrationBuilder.RenameColumn(
                name: "L0",
                table: "AlmaSmaFits",
                newName: "C0");
        }
    }
}
