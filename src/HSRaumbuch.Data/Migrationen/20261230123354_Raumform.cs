using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HubeSoft.Raumbuch.Daten.Migrationen
{
    /// <inheritdoc />
    public partial class Raumform : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "KanteNr",
                table: "Waende",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AbstandMm",
                table: "Tuerseiten",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Umriss",
                table: "Raeume",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AbstandMm",
                table: "Heizkoerper",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AbstandMm",
                table: "Fenster",
                type: "INTEGER",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "KanteNr",
                table: "Waende");

            migrationBuilder.DropColumn(
                name: "AbstandMm",
                table: "Tuerseiten");

            migrationBuilder.DropColumn(
                name: "Umriss",
                table: "Raeume");

            migrationBuilder.DropColumn(
                name: "AbstandMm",
                table: "Heizkoerper");

            migrationBuilder.DropColumn(
                name: "AbstandMm",
                table: "Fenster");
        }
    }
}
