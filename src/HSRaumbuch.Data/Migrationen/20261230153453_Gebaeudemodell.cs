using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HubeSoft.Raumbuch.Daten.Migrationen
{
    /// <inheritdoc />
    public partial class Gebaeudemodell : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Gebaeudemodelle",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ProjektId = table.Column<int>(type: "INTEGER", nullable: false),
                    Dateiname = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Kennung = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    Groesse = table.Column<long>(type: "INTEGER", nullable: false),
                    ZeitUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Benutzer = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Gebaeudemodelle", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Gebaeudemodelle_Projekte_ProjektId",
                        column: x => x.ProjektId,
                        principalTable: "Projekte",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Gebaeudemodelle_ProjektId",
                table: "Gebaeudemodelle",
                column: "ProjektId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Gebaeudemodelle");
        }
    }
}
