using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HubeSoft.Raumbuch.Daten.Migrationen
{
    /// <inheritdoc />
    public partial class Ausschreibung : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Ausschreibungen",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ProjektId = table.Column<int>(type: "INTEGER", nullable: false),
                    ZeitUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Benutzer = table.Column<string>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false),
                    Kennung = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    Positionen = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ausschreibungen", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Ausschreibungen_Projekte_ProjektId",
                        column: x => x.ProjektId,
                        principalTable: "Projekte",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AusschreibungInhalt",
                columns: table => new
                {
                    AusschreibungId = table.Column<int>(type: "INTEGER", nullable: false),
                    Daten = table.Column<byte[]>(type: "BLOB", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AusschreibungInhalt", x => x.AusschreibungId);
                    table.ForeignKey(
                        name: "FK_AusschreibungInhalt_Ausschreibungen_AusschreibungId",
                        column: x => x.AusschreibungId,
                        principalTable: "Ausschreibungen",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Ausschreibungen_ProjektId_ZeitUtc",
                table: "Ausschreibungen",
                columns: new[] { "ProjektId", "ZeitUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AusschreibungInhalt");

            migrationBuilder.DropTable(
                name: "Ausschreibungen");
        }
    }
}
