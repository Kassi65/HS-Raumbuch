using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HubeSoft.Raumbuch.Daten.Migrationen
{
    /// <inheritdoc />
    public partial class Raumeinheiten : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SollBrandschutz",
                table: "Raumtypen",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RaumeinheitId",
                table: "Raeume",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SollBrandschutz",
                table: "Raeume",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "RaumId",
                table: "Ausstattungen",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "INTEGER");

            migrationBuilder.AddColumn<int>(
                name: "RaumeinheitId",
                table: "Ausstattungen",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Raumeinheiten",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    GebaeudeId = table.Column<int>(type: "INTEGER", nullable: false),
                    Kurz = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Art = table.Column<int>(type: "INTEGER", nullable: false),
                    MinHoeheMm = table.Column<int>(type: "INTEGER", nullable: true),
                    MinTempWinter = table.Column<long>(type: "INTEGER", nullable: true),
                    MaxTempSommer = table.Column<long>(type: "INTEGER", nullable: true),
                    MinFeuchte = table.Column<int>(type: "INTEGER", nullable: true),
                    MaxFeuchte = table.Column<int>(type: "INTEGER", nullable: true),
                    MussKuehlung = table.Column<bool>(type: "INTEGER", nullable: true),
                    MinLuftwechsel = table.Column<long>(type: "INTEGER", nullable: true),
                    MinSchalldaemmung = table.Column<int>(type: "INTEGER", nullable: true),
                    MaxSchallpegel = table.Column<int>(type: "INTEGER", nullable: true),
                    MaxNachhallzeit = table.Column<long>(type: "INTEGER", nullable: true),
                    MinBeleuchtung = table.Column<int>(type: "INTEGER", nullable: true),
                    MinSteckdosen = table.Column<int>(type: "INTEGER", nullable: true),
                    MinDatenanschluesse = table.Column<int>(type: "INTEGER", nullable: true),
                    MussBarrierefrei = table.Column<bool>(type: "INTEGER", nullable: true),
                    SollBrandschutz = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    SollRauchableitung = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Rauchableitung = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    MinRauchquerschnitt = table.Column<long>(type: "INTEGER", nullable: true),
                    Rauchquerschnitt = table.Column<long>(type: "INTEGER", nullable: true),
                    Bemerkung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Kennzeichen = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Klasse = table.Column<string>(type: "TEXT", maxLength: 60, nullable: true),
                    Zusatzwerte = table.Column<string>(type: "TEXT", nullable: true),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Raumeinheiten", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Raumeinheiten_Gebaeude_GebaeudeId",
                        column: x => x.GebaeudeId,
                        principalTable: "Gebaeude",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Raeume_RaumeinheitId",
                table: "Raeume",
                column: "RaumeinheitId");

            migrationBuilder.CreateIndex(
                name: "IX_Ausstattungen_RaumeinheitId",
                table: "Ausstattungen",
                column: "RaumeinheitId");

            migrationBuilder.CreateIndex(
                name: "IX_Raumeinheiten_GebaeudeId_Kurz",
                table: "Raumeinheiten",
                columns: new[] { "GebaeudeId", "Kurz" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Raumeinheiten_Kennzeichen",
                table: "Raumeinheiten",
                column: "Kennzeichen");

            migrationBuilder.AddForeignKey(
                name: "FK_Ausstattungen_Raumeinheiten_RaumeinheitId",
                table: "Ausstattungen",
                column: "RaumeinheitId",
                principalTable: "Raumeinheiten",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Raeume_Raumeinheiten_RaumeinheitId",
                table: "Raeume",
                column: "RaumeinheitId",
                principalTable: "Raumeinheiten",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Ausstattungen_Raumeinheiten_RaumeinheitId",
                table: "Ausstattungen");

            migrationBuilder.DropForeignKey(
                name: "FK_Raeume_Raumeinheiten_RaumeinheitId",
                table: "Raeume");

            migrationBuilder.DropTable(
                name: "Raumeinheiten");

            migrationBuilder.DropIndex(
                name: "IX_Raeume_RaumeinheitId",
                table: "Raeume");

            migrationBuilder.DropIndex(
                name: "IX_Ausstattungen_RaumeinheitId",
                table: "Ausstattungen");

            migrationBuilder.DropColumn(
                name: "SollBrandschutz",
                table: "Raumtypen");

            migrationBuilder.DropColumn(
                name: "RaumeinheitId",
                table: "Raeume");

            migrationBuilder.DropColumn(
                name: "SollBrandschutz",
                table: "Raeume");

            migrationBuilder.DropColumn(
                name: "RaumeinheitId",
                table: "Ausstattungen");

            migrationBuilder.AlterColumn<int>(
                name: "RaumId",
                table: "Ausstattungen",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "INTEGER",
                oldNullable: true);
        }
    }
}
