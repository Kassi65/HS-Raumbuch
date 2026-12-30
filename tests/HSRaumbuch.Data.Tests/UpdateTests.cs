using HubeSoft.Raumbuch.Daten;
using HubeSoft.Raumbuch.Modell;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace HubeSoft.Raumbuch.Tests;

/// <summary>Aktualisiert eine Datenbank im Stand 1.0.0 mit vorhandenen Daten.</summary>
public sealed class UpdateTests : IDisposable
{
    private readonly string _ordner = Directory.CreateTempSubdirectory("hsrb-update-").FullName;
    public void Dispose() { SqliteConnection.ClearAllPools(); Directory.Delete(_ordner, true); }

    [Fact]
    public async Task Stand100_BehaeltAlleDatenUndWirdVorherGesichert()
    {
        var datei = Path.Combine(_ordner, "raumbuch.db");
        RaumbuchKontext Neu() => new(new DbContextOptionsBuilder<RaumbuchKontext>().UseSqlite(RaumbuchKontext.Verbindung(datei)).Options);
        await using (var db = Neu())
        {
            await db.GetService<IMigrator>().MigrateAsync("Anfang");
            // Nur Pflichtspalten; alle übrigen Zahlen und Haken stehen auf 0
            async Task Ein(string tabelle, params (string Spalte, object Wert)[] werte)
            {
                await using var c = new SqliteConnection(RaumbuchKontext.Verbindung(datei)); await c.OpenAsync();
                var spalten = werte.ToDictionary(w => w.Spalte, w => w.Wert);
                await using (var info = c.CreateCommand())
                {
                    info.CommandText = $"SELECT name, type FROM pragma_table_info('{tabelle}') WHERE \"notnull\" = 1";
                    await using var r = await info.ExecuteReaderAsync();
                    while (await r.ReadAsync()) spalten.TryAdd(r.GetString(0), r.GetString(1) == "INTEGER" ? 0L : r.GetString(0) == "GeaendertUtc" ? "2026-01-01 00:00:00" : "");
                }
                await using var b = c.CreateCommand();
                b.CommandText = $"INSERT INTO \"{tabelle}\" ({string.Join(",", spalten.Keys.Select(s => $"\"{s}\""))}) VALUES ({string.Join(",", spalten.Keys.Select(s => "$" + s))})";
                foreach (var (s, w) in spalten) b.Parameters.AddWithValue("$" + s, w);
                await b.ExecuteNonQueryAsync();
            }
            await Ein("AspNetUsers", ("Id", "u"), ("UserName", "anna"), ("Anzeigename", "Anna"), ("Aktiv", 1L));
            await Ein("Projekte", ("Id", 1L), ("Name", "Alt"), ("AbzugFlaeche", 2500L), ("AbzugLaenge", 1000L));
            await Ein("Projektrollen", ("Id", 1L), ("BenutzerId", "u"), ("ProjektId", 1L), ("Rolle", 2L), ("Fachbereiche", 15L));
            await Ein("Gebaeude", ("Id", 1L), ("ProjektId", 1L), ("Kurz", "A"), ("Name", "A"));
            await Ein("Geschosse", ("Id", 1L), ("GebaeudeId", 1L), ("Kurz", "EG"), ("Name", "EG"));
            await Ein("Raumtypen", ("Id", 1L), ("ProjektId", 1L), ("Name", "Büro"));
            await Ein("Raeume", ("Id", 1L), ("GebaeudeId", 1L), ("GeschossId", 1L), ("RaumtypId", 1L), ("Nummer", "1.1"), ("Bezeichnung", "Büro"), ("Flaeche", 12345L));
            await Ein("Ausstattungen", ("Id", 7L), ("RaumId", 1L), ("Bezeichnung", "Gerät"), ("Anzahl", 1L), ("WartungsintervallTage", 100L));
            await Ein("Wartung", ("Id", 1L), ("AusstattungId", 7L), ("Datum", "2026-02-01"), ("Beschreibung", "erste"), ("Kosten", 99500L), ("Version", 3L));
            await Ein("Wartung", ("Id", 2L), ("AusstattungId", 7L), ("Datum", "2026-05-01"), ("Beschreibung", "zweite"), ("Firma", "Muster"));
        }
        SqliteConnection.ClearAllPools();
        await using (var db = Neu())
        {
            await Datenbankpflege.VorbereitenAsync(db, datei, _ordner);
            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        }
        Assert.Single(Directory.GetFiles(_ordner, "*vor-update*.db"));

        var dienst = new Raumbuchdienst(new Fabrik(Neu), new()); var anna = new Nutzer("u", "Anna");
        Assert.Equal(Rolle.Verwaltung, (await dienst.RechteAsync(anna, 1)).Rolle);
        var r = Assert.Single(await dienst.RaeumeAsync(anna, 1)); Assert.Equal((12.345m, "Büro"), (r.Flaeche, r.Raumtyp!.Name));
        var a = Assert.Single(r.Ausstattungen);
        Assert.Equal([("zweite", (string?)"Muster", (decimal?)null, 0), ("erste", null, 99.5m, 3)], a.Wartungen.Select(w => (w.Beschreibung, w.Firma, w.Kosten, w.Version)));
        await dienst.LoeschenAsync(anna, typeof(Ausstattung), 7, a.Version);
        await using (var db = Neu()) Assert.Equal(0, await db.Set<Wartung>().CountAsync());
        Assert.Empty(await dienst.AusschreibungenAsync(anna, 1));
        Assert.Equal(19, (await dienst.ProjektAsync(anna, 1)).Mehrwertsteuer);
    }

    private sealed class Fabrik(Func<RaumbuchKontext> neu) : IDbContextFactory<RaumbuchKontext> { public RaumbuchKontext CreateDbContext() => neu(); }
}
