using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HubeSoft.Raumbuch.Daten.Migrationen
{
    /// <inheritdoc />
    public partial class Bedarfsprogramm : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Flaechenart",
                table: "Raumtypen",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Bedarfe",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ProjektId = table.Column<int>(type: "INTEGER", nullable: false),
                    RaumtypId = table.Column<int>(type: "INTEGER", nullable: false),
                    GebaeudeId = table.Column<int>(type: "INTEGER", nullable: true),
                    Anzahl = table.Column<int>(type: "INTEGER", nullable: false),
                    SollFlaeche = table.Column<long>(type: "INTEGER", nullable: true),
                    Bemerkung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bedarfe", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Bedarfe_Gebaeude_GebaeudeId",
                        column: x => x.GebaeudeId,
                        principalTable: "Gebaeude",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Bedarfe_Projekte_ProjektId",
                        column: x => x.ProjektId,
                        principalTable: "Projekte",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Bedarfe_Raumtypen_RaumtypId",
                        column: x => x.RaumtypId,
                        principalTable: "Raumtypen",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Bedarfe_GebaeudeId",
                table: "Bedarfe",
                column: "GebaeudeId");

            migrationBuilder.CreateIndex(
                name: "IX_Bedarfe_ProjektId",
                table: "Bedarfe",
                column: "ProjektId");

            migrationBuilder.CreateIndex(
                name: "IX_Bedarfe_RaumtypId",
                table: "Bedarfe",
                column: "RaumtypId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Bedarfe");

            migrationBuilder.DropColumn(
                name: "Flaechenart",
                table: "Raumtypen");
        }
    }
}
