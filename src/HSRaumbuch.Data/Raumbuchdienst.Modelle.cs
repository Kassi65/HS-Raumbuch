using System.IO.Compression;
using HubeSoft.Raumbuch.Modell;
using Microsoft.EntityFrameworkCore;

namespace HubeSoft.Raumbuch.Daten;

/// <summary>Ordner für Gebäudemodelle. Sie sind groß und jederzeit neu einzulesen; in der Datenbank würden sie jede Sicherung aufblähen.</summary>
public sealed class Modellablage(string ordner)
{
    public string Pfad(string kennung) => Path.Combine(ordner, kennung + ".ifc.gz");

    /// <summary>Packt den Inhalt und liefert seine Größe. Eine angefangene Datei bleibt nicht liegen.</summary>
    internal async Task<long> SchreibenAsync(string kennung, Stream inhalt)
    {
        Directory.CreateDirectory(ordner); var pfad = Pfad(kennung);
        try
        {
            long n = 0; var puffer = new byte[81920];
            await using var datei = File.Create(pfad); await using var gz = new GZipStream(datei, CompressionLevel.Fastest);
            for (int g; (g = await inhalt.ReadAsync(puffer)) > 0; n += g) await gz.WriteAsync(puffer.AsMemory(0, g));
            return n;
        }
        catch { Loeschen(kennung); throw; }
    }
    /// <summary>Wird die Datei gerade gelesen, bleibt sie liegen; ohne Eintrag in der Datenbank ist sie nicht mehr abrufbar.</summary>
    internal void Loeschen(string kennung) { try { File.Delete(Pfad(kennung)); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { } }
}

public sealed partial class Raumbuchdienst
{
    /// <summary>Neueste zuerst.</summary>
    public async Task<List<Gebaeudemodell>> ModelleAsync(Nutzer n, int projektId)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        await LesenPruefen(db, n, projektId);
        return await db.Gebaeudemodelle.AsNoTracking().Where(m => m.ProjektId == projektId).OrderByDescending(m => m.ZeitUtc).ThenByDescending(m => m.Id).ToListAsync();
    }

    /// <summary>Modell und Pfad der mit gzip gepackten Datei.</summary>
    public async Task<(Gebaeudemodell Modell, string Pfad)> ModellAsync(Nutzer n, int id)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        var m = await db.Gebaeudemodelle.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id) ?? throw new NichtGefundenException();
        await LesenPruefen(db, n, m.ProjektId);
        // Nach dem Zurückspielen einer Sicherung kann die Datei fehlen
        return modelle?.Pfad(m.Kennung) is { } pfad && File.Exists(pfad) ? (m, pfad) : throw new NichtGefundenException();
    }

    /// <summary>Legt ein Modell ab und ersetzt eine frühere Fassung mit demselben Dateinamen.</summary>
    public async Task<int> ModellAblegenAsync(Nutzer n, int projektId, string dateiname, Stream inhalt)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        if (!(await LesenPruefen(db, n, projektId)).Aendern(Fachbereich.Architektur)) throw new KeinZugriffException();
        if (modelle is null) throw new InvalidOperationException("Keine Modellablage.");
        dateiname = Path.GetFileName(dateiname.Trim()); if (dateiname.Length > 200) dateiname = dateiname[^200..];
        if (dateiname.Length == 0) throw new PruefException([new("Dateiname", "Pruef_Pflicht")]);
        var kennung = Guid.NewGuid().ToString("N"); var groesse = await modelle.SchreibenAsync(kennung, inhalt);
        try
        {
            var alt = await db.Gebaeudemodelle.Where(m => m.ProjektId == projektId && m.Dateiname == dateiname).ToListAsync();
            var neu = new Gebaeudemodell { ProjektId = projektId, Dateiname = dateiname, Kennung = kennung, Groesse = groesse, ZeitUtc = DateTime.UtcNow, Benutzer = n.Name };
            db.RemoveRange(alt); db.Add(neu); await db.SaveChangesAsync();
            foreach (var a in alt) modelle.Loeschen(a.Kennung);
            melder.Melden(projektId, null, n.Name);
            return neu.Id;
        }
        catch { modelle.Loeschen(kennung); throw; }
    }

    public async Task ModellLoeschenAsync(Nutzer n, int id)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        var m = await db.Gebaeudemodelle.FirstOrDefaultAsync(x => x.Id == id) ?? throw new NichtGefundenException();
        if (!(await LesenPruefen(db, n, m.ProjektId)).Aendern(Fachbereich.Architektur)) throw new KeinZugriffException();
        db.Remove(m); await db.SaveChangesAsync();
        modelle?.Loeschen(m.Kennung);
        melder.Melden(m.ProjektId, null, n.Name);
    }
}
