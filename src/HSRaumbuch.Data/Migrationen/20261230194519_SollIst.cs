using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HubeSoft.Raumbuch.Daten.Migrationen
{
    /// <inheritdoc />
    public partial class SollIst : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<bool>(
                name: "Tueroeffner",
                table: "Tuerseiten",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<bool>(
                name: "Scharfschaltung",
                table: "Tuerseiten",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<bool>(
                name: "Nutzungsrelevant",
                table: "Tuerseiten",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<bool>(
                name: "Bandseite",
                table: "Tuerseiten",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<bool>(
                name: "Tuerstopper",
                table: "Tueren",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<bool>(
                name: "StandfluegelPanik",
                table: "Tueren",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<bool>(
                name: "StandfluegelGlas",
                table: "Tueren",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<bool>(
                name: "Schliessfolge",
                table: "Tueren",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<bool>(
                name: "Rahmentuer",
                table: "Tueren",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<bool>(
                name: "Panikfunktion",
                table: "Tueren",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<bool>(
                name: "Falztreibriegel",
                table: "Tueren",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "INTEGER");

            migrationBuilder.AddColumn<int>(
                name: "MaxFeuchte",
                table: "Raumtypen",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "MaxNachhallzeit",
                table: "Raumtypen",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxSchallpegel",
                table: "Raumtypen",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MinFeuchte",
                table: "Raumtypen",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "MussKuehlung",
                table: "Raumtypen",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AlterColumn<bool>(
                name: "Wlan",
                table: "Raeume",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<bool>(
                name: "Scharfschaltung",
                table: "Raeume",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<bool>(
                name: "Rollstuhlgerecht",
                table: "Raeume",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<bool>(
                name: "Kuehlung",
                table: "Raeume",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<bool>(
                name: "Barrierefrei",
                table: "Raeume",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<bool>(
                name: "AbgesenkterBetrieb",
                table: "Raeume",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "INTEGER");

            migrationBuilder.AddColumn<int>(
                name: "MaxFeuchte",
                table: "Raeume",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "MaxNachhallzeit",
                table: "Raeume",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxSchallpegel",
                table: "Raeume",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "MaxTempSommer",
                table: "Raeume",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MinBeleuchtung",
                table: "Raeume",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MinDatenanschluesse",
                table: "Raeume",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MinFeuchte",
                table: "Raeume",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "MinFlaeche",
                table: "Raeume",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MinHoeheMm",
                table: "Raeume",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "MinLuftwechsel",
                table: "Raeume",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MinSchalldaemmung",
                table: "Raeume",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MinSteckdosen",
                table: "Raeume",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "MinTempWinter",
                table: "Raeume",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "MussBarrierefrei",
                table: "Raeume",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "MussKuehlung",
                table: "Raeume",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Austauschsprache",
                table: "Projekte",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<bool>(
                name: "Waermegedaemmt",
                table: "Fenster",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<bool>(
                name: "Warmwasser",
                table: "Entnahmestelle",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "INTEGER");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MaxFeuchte",
                table: "Raumtypen");

            migrationBuilder.DropColumn(
                name: "MaxNachhallzeit",
                table: "Raumtypen");

            migrationBuilder.DropColumn(
                name: "MaxSchallpegel",
                table: "Raumtypen");

            migrationBuilder.DropColumn(
                name: "MinFeuchte",
                table: "Raumtypen");

            migrationBuilder.DropColumn(
                name: "MussKuehlung",
                table: "Raumtypen");

            migrationBuilder.DropColumn(
                name: "MaxFeuchte",
                table: "Raeume");

            migrationBuilder.DropColumn(
                name: "MaxNachhallzeit",
                table: "Raeume");

            migrationBuilder.DropColumn(
                name: "MaxSchallpegel",
                table: "Raeume");

            migrationBuilder.DropColumn(
                name: "MaxTempSommer",
                table: "Raeume");

            migrationBuilder.DropColumn(
                name: "MinBeleuchtung",
                table: "Raeume");

            migrationBuilder.DropColumn(
                name: "MinDatenanschluesse",
                table: "Raeume");

            migrationBuilder.DropColumn(
                name: "MinFeuchte",
                table: "Raeume");

            migrationBuilder.DropColumn(
                name: "MinFlaeche",
                table: "Raeume");

            migrationBuilder.DropColumn(
                name: "MinHoeheMm",
                table: "Raeume");

            migrationBuilder.DropColumn(
                name: "MinLuftwechsel",
                table: "Raeume");

            migrationBuilder.DropColumn(
                name: "MinSchalldaemmung",
                table: "Raeume");

            migrationBuilder.DropColumn(
                name: "MinSteckdosen",
                table: "Raeume");

            migrationBuilder.DropColumn(
                name: "MinTempWinter",
                table: "Raeume");

            migrationBuilder.DropColumn(
                name: "MussBarrierefrei",
                table: "Raeume");

            migrationBuilder.DropColumn(
                name: "MussKuehlung",
                table: "Raeume");

            migrationBuilder.DropColumn(
                name: "Austauschsprache",
                table: "Projekte");

            migrationBuilder.AlterColumn<bool>(
                name: "Tueroeffner",
                table: "Tuerseiten",
                type: "INTEGER",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "Scharfschaltung",
                table: "Tuerseiten",
                type: "INTEGER",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "Nutzungsrelevant",
                table: "Tuerseiten",
                type: "INTEGER",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "Bandseite",
                table: "Tuerseiten",
                type: "INTEGER",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "Tuerstopper",
                table: "Tueren",
                type: "INTEGER",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "StandfluegelPanik",
                table: "Tueren",
                type: "INTEGER",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "StandfluegelGlas",
                table: "Tueren",
                type: "INTEGER",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "Schliessfolge",
                table: "Tueren",
                type: "INTEGER",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "Rahmentuer",
                table: "Tueren",
                type: "INTEGER",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "Panikfunktion",
                table: "Tueren",
                type: "INTEGER",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "Falztreibriegel",
                table: "Tueren",
                type: "INTEGER",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "Wlan",
                table: "Raeume",
                type: "INTEGER",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "Scharfschaltung",
                table: "Raeume",
                type: "INTEGER",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "Rollstuhlgerecht",
                table: "Raeume",
                type: "INTEGER",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "Kuehlung",
                table: "Raeume",
                type: "INTEGER",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "Barrierefrei",
                table: "Raeume",
                type: "INTEGER",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "AbgesenkterBetrieb",
                table: "Raeume",
                type: "INTEGER",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "Waermegedaemmt",
                table: "Fenster",
                type: "INTEGER",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "Warmwasser",
                table: "Entnahmestelle",
                type: "INTEGER",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "INTEGER",
                oldNullable: true);
        }
    }
}
