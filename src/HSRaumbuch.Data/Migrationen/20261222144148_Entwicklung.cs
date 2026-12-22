using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HubeSoft.Raumbuch.Daten.Migrationen
{
    /// <inheritdoc />
    public partial class Entwicklung : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Gewerk",
                table: "Preise",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Langtext",
                table: "Preise",
                type: "TEXT",
                maxLength: 8000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Sonnenschutz",
                table: "Fenster",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Projektstaende",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ProjektId = table.Column<int>(type: "INTEGER", nullable: false),
                    ZeitUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Benutzer = table.Column<string>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 120, nullable: true),
                    Raeume = table.Column<int>(type: "INTEGER", nullable: false),
                    Flaeche = table.Column<long>(type: "INTEGER", nullable: false),
                    Einzelkosten = table.Column<long>(type: "INTEGER", nullable: true),
                    Netto = table.Column<long>(type: "INTEGER", nullable: true),
                    Brutto = table.Column<long>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Projektstaende", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Projektstaende_Projekte_ProjektId",
                        column: x => x.ProjektId,
                        principalTable: "Projekte",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProjektstandInhalt",
                columns: table => new
                {
                    ProjektstandId = table.Column<int>(type: "INTEGER", nullable: false),
                    Daten = table.Column<byte[]>(type: "BLOB", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjektstandInhalt", x => x.ProjektstandId);
                    table.ForeignKey(
                        name: "FK_ProjektstandInhalt_Projektstaende_ProjektstandId",
                        column: x => x.ProjektstandId,
                        principalTable: "Projektstaende",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Projektstaende_ProjektId_ZeitUtc",
                table: "Projektstaende",
                columns: new[] { "ProjektId", "ZeitUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProjektstandInhalt");

            migrationBuilder.DropTable(
                name: "Projektstaende");

            migrationBuilder.DropColumn(
                name: "Gewerk",
                table: "Preise");

            migrationBuilder.DropColumn(
                name: "Langtext",
                table: "Preise");

            migrationBuilder.DropColumn(
                name: "Sonnenschutz",
                table: "Fenster");
        }
    }
}
