using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HubeSoft.Raumbuch.Daten.Migrationen
{
    /// <summary>
    /// Bisher war „Nein“ nicht von „nicht angegeben“ zu unterscheiden, deshalb wird jedes „Nein“ zu „nicht angegeben“.
    /// Getrennt von der Schemaänderung, weil SQLite die Tabellen dort neu aufbaut. Die höhere Version verhindert,
    /// dass früher heruntergeladene Excel-Vorlagen das alte „Nein“ zurückschreiben.
    /// </summary>
    public partial class NichtAngegeben : Migration
    {
        private static readonly (string Tabelle, string[] Spalten)[] JaNein =
        [
            ("Raeume", ["AbgesenkterBetrieb", "Kuehlung", "Scharfschaltung", "Wlan", "Barrierefrei", "Rollstuhlgerecht"]),
            ("Fenster", ["Waermegedaemmt"]),
            ("Tueren", ["Rahmentuer", "Tuerstopper", "Panikfunktion", "StandfluegelGlas", "Schliessfolge", "Falztreibriegel", "StandfluegelPanik"]),
            ("Tuerseiten", ["Bandseite", "Tueroeffner", "Scharfschaltung", "Nutzungsrelevant"]),
            ("Entnahmestelle", ["Warmwasser"])
        ];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // „Kühlung erforderlich“ und „Schallpegel höchstens“ waren Sollangaben und gelten sonst als geplanter Istwert
            migrationBuilder.Sql("UPDATE Raeume SET MussKuehlung = NULLIF(Kuehlung, 0), Kuehlung = NULL, MaxSchallpegel = Schallpegel, Schallpegel = NULL, Version = Version + 1 WHERE Kuehlung = 1 OR Schallpegel IS NOT NULL;");
            foreach (var (tabelle, spalten) in JaNein)
                migrationBuilder.Sql($"UPDATE {tabelle} SET {string.Join(", ", System.Linq.Enumerable.Select(spalten, s => $"{s} = NULLIF({s}, 0)"))}, Version = Version + 1 WHERE {string.Join(" OR ", System.Linq.Enumerable.Select(spalten, s => $"{s} = 0"))};");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) =>
            migrationBuilder.Sql("UPDATE Raeume SET Kuehlung = COALESCE(Kuehlung, MussKuehlung), Schallpegel = COALESCE(Schallpegel, MaxSchallpegel);");
    }
}
