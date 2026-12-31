using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HubeSoft.Raumbuch.Daten.Migrationen
{
    /// <inheritdoc />
    public partial class Kennzeichen : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Kennzeichen",
                table: "Waende",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Klasse",
                table: "Waende",
                type: "TEXT",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Kennzeichen",
                table: "Tueren",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Klasse",
                table: "Tueren",
                type: "TEXT",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Kennzeichen",
                table: "Sanitaerobjekt",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Klasse",
                table: "Sanitaerobjekt",
                type: "TEXT",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Klasse",
                table: "Raumtypen",
                type: "TEXT",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Kennzeichen",
                table: "Raeume",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Klasse",
                table: "Raeume",
                type: "TEXT",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Klassifikationsausgabe",
                table: "Projekte",
                type: "TEXT",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Klassifikationssystem",
                table: "Projekte",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Kennzeichen",
                table: "Medienanschluss",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Klasse",
                table: "Medienanschluss",
                type: "TEXT",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Kennzeichen",
                table: "Leuchte",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Klasse",
                table: "Leuchte",
                type: "TEXT",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Kennzeichen",
                table: "Heizkoerper",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Klasse",
                table: "Heizkoerper",
                type: "TEXT",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Kennzeichen",
                table: "Geschosse",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Klasse",
                table: "Geschosse",
                type: "TEXT",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Kennzeichen",
                table: "Gebaeude",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Klasse",
                table: "Gebaeude",
                type: "TEXT",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Kennzeichen",
                table: "Fenster",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Klasse",
                table: "Fenster",
                type: "TEXT",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Kennzeichen",
                table: "Entwaesserung",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Klasse",
                table: "Entwaesserung",
                type: "TEXT",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Kennzeichen",
                table: "Entnahmestelle",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Klasse",
                table: "Entnahmestelle",
                type: "TEXT",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Kennzeichen",
                table: "Elektroanschluss",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Klasse",
                table: "Elektroanschluss",
                type: "TEXT",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Kennzeichen",
                table: "Datenanschluss",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Klasse",
                table: "Datenanschluss",
                type: "TEXT",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Kennzeichen",
                table: "Brandmelder",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Klasse",
                table: "Brandmelder",
                type: "TEXT",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Kennzeichen",
                table: "Bereiche",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Klasse",
                table: "Bereiche",
                type: "TEXT",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Kennzeichen",
                table: "Ausstattungen",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Klasse",
                table: "Ausstattungen",
                type: "TEXT",
                maxLength: 60,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Waende_Kennzeichen",
                table: "Waende",
                column: "Kennzeichen");

            migrationBuilder.CreateIndex(
                name: "IX_Tueren_Kennzeichen",
                table: "Tueren",
                column: "Kennzeichen");

            migrationBuilder.CreateIndex(
                name: "IX_Sanitaerobjekt_Kennzeichen",
                table: "Sanitaerobjekt",
                column: "Kennzeichen");

            migrationBuilder.CreateIndex(
                name: "IX_Raeume_Kennzeichen",
                table: "Raeume",
                column: "Kennzeichen");

            migrationBuilder.CreateIndex(
                name: "IX_Medienanschluss_Kennzeichen",
                table: "Medienanschluss",
                column: "Kennzeichen");

            migrationBuilder.CreateIndex(
                name: "IX_Leuchte_Kennzeichen",
                table: "Leuchte",
                column: "Kennzeichen");

            migrationBuilder.CreateIndex(
                name: "IX_Heizkoerper_Kennzeichen",
                table: "Heizkoerper",
                column: "Kennzeichen");

            migrationBuilder.CreateIndex(
                name: "IX_Geschosse_Kennzeichen",
                table: "Geschosse",
                column: "Kennzeichen");

            migrationBuilder.CreateIndex(
                name: "IX_Gebaeude_Kennzeichen",
                table: "Gebaeude",
                column: "Kennzeichen");

            migrationBuilder.CreateIndex(
                name: "IX_Fenster_Kennzeichen",
                table: "Fenster",
                column: "Kennzeichen");

            migrationBuilder.CreateIndex(
                name: "IX_Entwaesserung_Kennzeichen",
                table: "Entwaesserung",
                column: "Kennzeichen");

            migrationBuilder.CreateIndex(
                name: "IX_Entnahmestelle_Kennzeichen",
                table: "Entnahmestelle",
                column: "Kennzeichen");

            migrationBuilder.CreateIndex(
                name: "IX_Elektroanschluss_Kennzeichen",
                table: "Elektroanschluss",
                column: "Kennzeichen");

            migrationBuilder.CreateIndex(
                name: "IX_Datenanschluss_Kennzeichen",
                table: "Datenanschluss",
                column: "Kennzeichen");

            migrationBuilder.CreateIndex(
                name: "IX_Brandmelder_Kennzeichen",
                table: "Brandmelder",
                column: "Kennzeichen");

            migrationBuilder.CreateIndex(
                name: "IX_Bereiche_Kennzeichen",
                table: "Bereiche",
                column: "Kennzeichen");

            migrationBuilder.CreateIndex(
                name: "IX_Ausstattungen_Kennzeichen",
                table: "Ausstattungen",
                column: "Kennzeichen");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Waende_Kennzeichen",
                table: "Waende");

            migrationBuilder.DropIndex(
                name: "IX_Tueren_Kennzeichen",
                table: "Tueren");

            migrationBuilder.DropIndex(
                name: "IX_Sanitaerobjekt_Kennzeichen",
                table: "Sanitaerobjekt");

            migrationBuilder.DropIndex(
                name: "IX_Raeume_Kennzeichen",
                table: "Raeume");

            migrationBuilder.DropIndex(
                name: "IX_Medienanschluss_Kennzeichen",
                table: "Medienanschluss");

            migrationBuilder.DropIndex(
                name: "IX_Leuchte_Kennzeichen",
                table: "Leuchte");

            migrationBuilder.DropIndex(
                name: "IX_Heizkoerper_Kennzeichen",
                table: "Heizkoerper");

            migrationBuilder.DropIndex(
                name: "IX_Geschosse_Kennzeichen",
                table: "Geschosse");

            migrationBuilder.DropIndex(
                name: "IX_Gebaeude_Kennzeichen",
                table: "Gebaeude");

            migrationBuilder.DropIndex(
                name: "IX_Fenster_Kennzeichen",
                table: "Fenster");

            migrationBuilder.DropIndex(
                name: "IX_Entwaesserung_Kennzeichen",
                table: "Entwaesserung");

            migrationBuilder.DropIndex(
                name: "IX_Entnahmestelle_Kennzeichen",
                table: "Entnahmestelle");

            migrationBuilder.DropIndex(
                name: "IX_Elektroanschluss_Kennzeichen",
                table: "Elektroanschluss");

            migrationBuilder.DropIndex(
                name: "IX_Datenanschluss_Kennzeichen",
                table: "Datenanschluss");

            migrationBuilder.DropIndex(
                name: "IX_Brandmelder_Kennzeichen",
                table: "Brandmelder");

            migrationBuilder.DropIndex(
                name: "IX_Bereiche_Kennzeichen",
                table: "Bereiche");

            migrationBuilder.DropIndex(
                name: "IX_Ausstattungen_Kennzeichen",
                table: "Ausstattungen");

            migrationBuilder.DropColumn(
                name: "Kennzeichen",
                table: "Waende");

            migrationBuilder.DropColumn(
                name: "Klasse",
                table: "Waende");

            migrationBuilder.DropColumn(
                name: "Kennzeichen",
                table: "Tueren");

            migrationBuilder.DropColumn(
                name: "Klasse",
                table: "Tueren");

            migrationBuilder.DropColumn(
                name: "Kennzeichen",
                table: "Sanitaerobjekt");

            migrationBuilder.DropColumn(
                name: "Klasse",
                table: "Sanitaerobjekt");

            migrationBuilder.DropColumn(
                name: "Klasse",
                table: "Raumtypen");

            migrationBuilder.DropColumn(
                name: "Kennzeichen",
                table: "Raeume");

            migrationBuilder.DropColumn(
                name: "Klasse",
                table: "Raeume");

            migrationBuilder.DropColumn(
                name: "Klassifikationsausgabe",
                table: "Projekte");

            migrationBuilder.DropColumn(
                name: "Klassifikationssystem",
                table: "Projekte");

            migrationBuilder.DropColumn(
                name: "Kennzeichen",
                table: "Medienanschluss");

            migrationBuilder.DropColumn(
                name: "Klasse",
                table: "Medienanschluss");

            migrationBuilder.DropColumn(
                name: "Kennzeichen",
                table: "Leuchte");

            migrationBuilder.DropColumn(
                name: "Klasse",
                table: "Leuchte");

            migrationBuilder.DropColumn(
                name: "Kennzeichen",
                table: "Heizkoerper");

            migrationBuilder.DropColumn(
                name: "Klasse",
                table: "Heizkoerper");

            migrationBuilder.DropColumn(
                name: "Kennzeichen",
                table: "Geschosse");

            migrationBuilder.DropColumn(
                name: "Klasse",
                table: "Geschosse");

            migrationBuilder.DropColumn(
                name: "Kennzeichen",
                table: "Gebaeude");

            migrationBuilder.DropColumn(
                name: "Klasse",
                table: "Gebaeude");

            migrationBuilder.DropColumn(
                name: "Kennzeichen",
                table: "Fenster");

            migrationBuilder.DropColumn(
                name: "Klasse",
                table: "Fenster");

            migrationBuilder.DropColumn(
                name: "Kennzeichen",
                table: "Entwaesserung");

            migrationBuilder.DropColumn(
                name: "Klasse",
                table: "Entwaesserung");

            migrationBuilder.DropColumn(
                name: "Kennzeichen",
                table: "Entnahmestelle");

            migrationBuilder.DropColumn(
                name: "Klasse",
                table: "Entnahmestelle");

            migrationBuilder.DropColumn(
                name: "Kennzeichen",
                table: "Elektroanschluss");

            migrationBuilder.DropColumn(
                name: "Klasse",
                table: "Elektroanschluss");

            migrationBuilder.DropColumn(
                name: "Kennzeichen",
                table: "Datenanschluss");

            migrationBuilder.DropColumn(
                name: "Klasse",
                table: "Datenanschluss");

            migrationBuilder.DropColumn(
                name: "Kennzeichen",
                table: "Brandmelder");

            migrationBuilder.DropColumn(
                name: "Klasse",
                table: "Brandmelder");

            migrationBuilder.DropColumn(
                name: "Kennzeichen",
                table: "Bereiche");

            migrationBuilder.DropColumn(
                name: "Klasse",
                table: "Bereiche");

            migrationBuilder.DropColumn(
                name: "Kennzeichen",
                table: "Ausstattungen");

            migrationBuilder.DropColumn(
                name: "Klasse",
                table: "Ausstattungen");
        }
    }
}
