using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HubeSoft.Raumbuch.Daten.Migrationen
{
    /// <inheritdoc />
    public partial class Abnahme : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Fach",
                table: "Katalog",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Gewerk",
                table: "Katalog",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MangelId",
                table: "Anhaenge",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Maengel",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ProjektId = table.Column<int>(type: "INTEGER", nullable: false),
                    RaumId = table.Column<int>(type: "INTEGER", nullable: false),
                    Nummer = table.Column<int>(type: "INTEGER", nullable: false),
                    Gewerk = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Beschreibung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                    Wesentlich = table.Column<bool>(type: "INTEGER", nullable: false),
                    Firma = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Frist = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Maengel", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Maengel_Raeume_RaumId",
                        column: x => x.RaumId,
                        principalTable: "Raeume",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Nummernkreise",
                columns: table => new
                {
                    ProjektId = table.Column<int>(type: "INTEGER", nullable: false),
                    Letzte = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Nummernkreise", x => x.ProjektId);
                    table.ForeignKey(
                        name: "FK_Nummernkreise_Projekte_ProjektId",
                        column: x => x.ProjektId,
                        principalTable: "Projekte",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Pruefergebnisse",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RaumId = table.Column<int>(type: "INTEGER", nullable: false),
                    Gewerk = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Pruefpunkt = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    TextDe = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    TextEn = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    TextEs = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    TextFr = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    Ergebnis = table.Column<int>(type: "INTEGER", nullable: false),
                    Bemerkung = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pruefergebnisse", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Pruefergebnisse_Raeume_RaumId",
                        column: x => x.RaumId,
                        principalTable: "Raeume",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Raumstaende",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RaumId = table.Column<int>(type: "INTEGER", nullable: false),
                    Gewerk = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Stand = table.Column<int>(type: "INTEGER", nullable: false),
                    SollBeginn = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    SollEnde = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    AusgefuehrtAm = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    AusgefuehrtVon = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    AbgenommenAm = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    AbgenommenVon = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Ruecknahmegrund = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Raumstaende", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Raumstaende_Raeume_RaumId",
                        column: x => x.RaumId,
                        principalTable: "Raeume",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Anhaenge_MangelId",
                table: "Anhaenge",
                column: "MangelId");

            migrationBuilder.CreateIndex(
                name: "IX_Maengel_ProjektId_Nummer",
                table: "Maengel",
                columns: new[] { "ProjektId", "Nummer" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Maengel_RaumId",
                table: "Maengel",
                column: "RaumId");

            migrationBuilder.CreateIndex(
                name: "IX_Pruefergebnisse_RaumId_Gewerk_Pruefpunkt",
                table: "Pruefergebnisse",
                columns: new[] { "RaumId", "Gewerk", "Pruefpunkt" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Raumstaende_RaumId_Gewerk",
                table: "Raumstaende",
                columns: new[] { "RaumId", "Gewerk" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Anhaenge_Maengel_MangelId",
                table: "Anhaenge",
                column: "MangelId",
                principalTable: "Maengel",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Anhaenge_Maengel_MangelId",
                table: "Anhaenge");

            migrationBuilder.DropTable(
                name: "Maengel");

            migrationBuilder.DropTable(
                name: "Nummernkreise");

            migrationBuilder.DropTable(
                name: "Pruefergebnisse");

            migrationBuilder.DropTable(
                name: "Raumstaende");

            migrationBuilder.DropIndex(
                name: "IX_Anhaenge_MangelId",
                table: "Anhaenge");

            migrationBuilder.DropColumn(
                name: "Fach",
                table: "Katalog");

            migrationBuilder.DropColumn(
                name: "Gewerk",
                table: "Katalog");

            migrationBuilder.DropColumn(
                name: "MangelId",
                table: "Anhaenge");
        }
    }
}
