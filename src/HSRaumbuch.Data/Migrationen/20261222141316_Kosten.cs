using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HubeSoft.Raumbuch.Daten.Migrationen
{
    /// <inheritdoc />
    public partial class Kosten : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Aussenwand",
                table: "Waende",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<long>(
                name: "Kostenkennwert",
                table: "Raumtypen",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "Mehrwertsteuer",
                table: "Projekte",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "Preisanpassung",
                table: "Projekte",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "Unvorhergesehenes",
                table: "Projekte",
                type: "INTEGER",
                nullable: true);

            // Tausendstel: bestehende Projekte erhalten dieselbe Vorgabe wie neue (19 %)
            migrationBuilder.Sql("UPDATE Projekte SET Mehrwertsteuer = 19000");

            migrationBuilder.CreateTable(
                name: "Preise",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ProjektId = table.Column<int>(type: "INTEGER", nullable: true),
                    Bauteilart = table.Column<int>(type: "INTEGER", nullable: false),
                    Schluessel = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Bezeichnung = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Kostengruppe = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Einheit = table.Column<int>(type: "INTEGER", nullable: false),
                    Einheitspreis = table.Column<long>(type: "INTEGER", nullable: false),
                    Zaehlweise = table.Column<int>(type: "INTEGER", nullable: false),
                    Preisstand = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    Bemerkung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Preise", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Preise_Projekte_ProjektId",
                        column: x => x.ProjektId,
                        principalTable: "Projekte",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Preise_ProjektId",
                table: "Preise",
                column: "ProjektId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Preise");

            migrationBuilder.DropColumn(
                name: "Aussenwand",
                table: "Waende");

            migrationBuilder.DropColumn(
                name: "Kostenkennwert",
                table: "Raumtypen");

            migrationBuilder.DropColumn(
                name: "Mehrwertsteuer",
                table: "Projekte");

            migrationBuilder.DropColumn(
                name: "Preisanpassung",
                table: "Projekte");

            migrationBuilder.DropColumn(
                name: "Unvorhergesehenes",
                table: "Projekte");
        }
    }
}
