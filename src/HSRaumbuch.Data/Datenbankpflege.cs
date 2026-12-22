using HubeSoft.Raumbuch.Modell;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace HubeSoft.Raumbuch.Daten;

public static class Datenbankpflege
{
    /// <summary>Legt die Datenbank an oder aktualisiert sie. Vor jeder Aktualisierung entsteht eine Sicherung.</summary>
    public static async Task VorbereitenAsync(RaumbuchKontext db, string datei, string sicherungsordner)
    {
        if (File.Exists(datei) && (await db.Database.GetPendingMigrationsAsync()).Any() && (await db.Database.GetAppliedMigrationsAsync()).Any())
            await SichernAsync(datei, sicherungsordner, "vor-update");
        await db.Database.MigrateAsync();
        await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;");
        await Kataloge.ErgaenzenAsync(db);
    }

    /// <summary>Widerspruchsfreie Kopie im laufenden Betrieb.</summary>
    public static async Task<string> SichernAsync(string datei, string ordner, string art = "auto")
    {
        Directory.CreateDirectory(ordner);
        var ziel = Path.Combine(ordner, $"raumbuch-{DateTime.Now:yyyyMMdd-HHmmss}-{art}.db");
        await using var c = new SqliteConnection(RaumbuchKontext.Verbindung(datei));
        await c.OpenAsync();
        await using var b = c.CreateCommand();
        b.CommandText = "VACUUM INTO $ziel";
        b.Parameters.AddWithValue("$ziel", ziel);
        await b.ExecuteNonQueryAsync();
        return ziel;
    }

    /// <summary>Behält die neuesten täglichen Sicherungen. Andere Sicherungen werden nie automatisch gelöscht.</summary>
    public static void Aufraeumen(string ordner, int behalten)
    {
        foreach (var f in Directory.EnumerateFiles(ordner, "raumbuch-*-auto.db").OrderByDescending(f => f, StringComparer.Ordinal).Skip(behalten)) File.Delete(f);
    }

    /// <summary>Spielt eine Sicherung zurück. Nur bei beendetem Dienst; der bisherige Stand wird vorher gesichert.</summary>
    public static async Task ZurueckspielenAsync(string sicherung, string datei, string ordner)
    {
        await using (var c = new SqliteConnection($"Data Source={sicherung};Mode=ReadOnly"))
        {
            await c.OpenAsync();
            await using var b = c.CreateCommand();
            b.CommandText = "PRAGMA integrity_check";
            if ((string?)await b.ExecuteScalarAsync() != "ok") throw new InvalidDataException(sicherung);
            b.CommandText = "SELECT COUNT(*) FROM Raeume";
            await b.ExecuteScalarAsync();
        }
        if (File.Exists(datei)) await SichernAsync(datei, ordner, "vor-restore");
        SqliteConnection.ClearAllPools();
        File.Delete(datei + "-wal"); File.Delete(datei + "-shm");
        File.Copy(sicherung, datei, true);
    }
}

public static class Kataloge
{
    /// <summary>Fügt fehlende Auswahlwerte hinzu, ohne vorhandene zu ändern.</summary>
    public static async Task ErgaenzenAsync(RaumbuchKontext db)
    {
        var da = (await db.Katalog.Select(k => k.Art + "\t" + k.Schluessel).ToListAsync()).ToHashSet();
        db.Katalog.AddRange(Alle().Where(k => !da.Contains(k.Art + "\t" + k.Schluessel)));
        await db.SaveChangesAsync();
    }

    public static IEnumerable<Katalogeintrag> Alle()
    {
        using var s = new StreamReader(typeof(Kataloge).Assembly.GetManifestResourceStream("Kataloge.tsv")!);
        var schichten = new Dictionary<string, List<string[]>>();
        var sort = 0; string? art = null;
        while (s.ReadLine() is { } zeile)
        {
            if (zeile.Length == 0 || zeile[0] == '#') continue;
            var t = zeile.Split('\t');
            if (t[0] != art) { art = t[0]; sort = 0; }
            if (art[0] == '_') { if (!schichten.TryGetValue(art, out var l)) schichten[art] = l = []; l.Add(t); continue; }
            yield return Neu(art, t[1], [.. t.Skip(2)], sort += 10);
        }
        // Aufbauten sind Kombinationen aus Kern und Schichten; Schlüssel wie im Altprogramm (WA M 53)
        foreach (var (ziel, praefix, teile) in new[] {
            ("Wandaufbau", "WA", new[] { "_WandKern", "_WandSchicht", "_WandBeschichtung" }),
            ("Bodenaufbau", "BA", ["_BodenKern", "_BodenDaemmung", "_BodenEstrich", "_BodenBelag"]),
            ("Deckenaufbau", "DA", ["_DeckenKern", "_DeckenSchicht", "_DeckenBeschichtung"]) })
        {
            sort = 0;
            IEnumerable<string[][]> kombi = [[]];
            foreach (var teil in teile) kombi = kombi.SelectMany(k => schichten[teil].Select(x => k.Append(x).ToArray()));
            foreach (var k in kombi)
            {
                if (ziel == "Wandaufbau" && k[0][1] == "T" && k[1][1] is "0" or "5") continue; // Ständerwand braucht eine Beplankung, keinen Putz
                yield return Neu(ziel, $"{praefix} {k[0][1]} {string.Concat(k.Skip(1).Select(x => x[1]))}",
                    [.. Enumerable.Range(2, 4).Select(i => string.Join(" · ", k.Where(x => x[1] != "0").Select(x => x[i])))], sort += 10);
            }
        }
    }

    private static Katalogeintrag Neu(string art, string schluessel, string[] t, int sort) => new()
    {
        Art = art, Schluessel = schluessel, Sortierung = sort, Version = 1, GeaendertUtc = DateTime.UtcNow, GeaendertVon = "HS-Raumbuch",
        TextDe = t is [{ Length: > 0 } a, ..] ? a : schluessel, TextEn = t.ElementAtOrDefault(1), TextEs = t.ElementAtOrDefault(2), TextFr = t.ElementAtOrDefault(3),
        Fach = art == "Gewerk" ? Enum.Parse<Fachbereich>(t[4]) : null, Gewerk = art == "Pruefpunkt" ? t[4] : null
    };
}
