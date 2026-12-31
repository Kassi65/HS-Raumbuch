using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HubeSoft.Raumbuch.Daten.Migrationen
{
    /// <inheritdoc />
    public partial class EigeneMerkmale : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Zusatzwerte",
                table: "Raumtypen",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Zusatzwerte",
                table: "Raeume",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Merkmale",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ProjektId = table.Column<int>(type: "INTEGER", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Kennung = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    Art = table.Column<int>(type: "INTEGER", nullable: false),
                    Einheit = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    Fach = table.Column<int>(type: "INTEGER", nullable: false),
                    Vergleich = table.Column<int>(type: "INTEGER", nullable: false),
                    Reihenfolge = table.Column<int>(type: "INTEGER", nullable: true),
                    Aktiv = table.Column<bool>(type: "INTEGER", nullable: false),
                    Auswahlwerte = table.Column<string>(type: "TEXT", maxLength: 4000, nullable: true),
                    IfcSatz = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    IfcName = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Merkmale", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Merkmale_Projekte_ProjektId",
                        column: x => x.ProjektId,
                        principalTable: "Projekte",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Merkmale_ProjektId_Kennung",
                table: "Merkmale",
                columns: new[] { "ProjektId", "Kennung" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Merkmale");

            migrationBuilder.DropColumn(
                name: "Zusatzwerte",
                table: "Raumtypen");

            migrationBuilder.DropColumn(
                name: "Zusatzwerte",
                table: "Raeume");
        }
    }
}
