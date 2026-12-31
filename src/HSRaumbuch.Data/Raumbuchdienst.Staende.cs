using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;
using Microsoft.EntityFrameworkCore;

namespace HubeSoft.Raumbuch.Daten;

/// <summary>Projektstände: Mengen und Kosten zu einem Zeitpunkt, von Hand benannt oder täglich selbst gespeichert.</summary>
public sealed partial class Raumbuchdienst
{
    /// <summary>Stände in zeitlicher Folge, ohne Einzelwerte.</summary>
    public async Task<List<Projektstand>> StaendeAsync(Nutzer n, int projektId)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        var recht = await LesenPruefen(db, n, projektId);
        var l = await db.Projektstaende.AsNoTracking().Where(s => s.ProjektId == projektId).OrderBy(s => s.ZeitUtc).ThenBy(s => s.Id).ToListAsync();
        if (!recht.Kosten) foreach (var s in l) (s.Einzelkosten, s.Netto, s.Brutto) = (null, null, null);
        return l;
    }

    /// <summary>Einzelwerte eines Stands; id null = aktuelle Daten (Id 0).</summary>
    public async Task<Projektstand> StandAsync(Nutzer n, int projektId, int? id)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        var recht = await LesenPruefen(db, n, projektId);
        var s = id is null ? await Erfassen(db, projektId) : await db.Projektstaende.AsNoTracking().Include(x => x.Inhalt).FirstOrDefaultAsync(x => x.Id == id && x.ProjektId == projektId) ?? throw new NichtGefundenException();
        if (recht.Kosten) return s;
        (s.Einzelkosten, s.Netto, s.Brutto) = (null, null, null);
        s.Inhalt!.Daten = (Standdaten.Entpacken(s.Inhalt.Daten) with { Kosten = [] }).Packen();
        return s;
    }

    public async Task<int> StandSpeichernAsync(Nutzer n, int projektId, string name, DateTime? zeitUtc = null)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        var recht = await LesenPruefen(db, n, projektId);
        if (!recht.StandSpeichern) throw new KeinZugriffException();
        name = name.Trim();
        if (name.Length is 0) throw new PruefException([new("Name", "Pruef_Pflicht")]);
        if (name.Length > 120) throw new PruefException([new("Name", "Pruef_Laenge", 120)]);
        var s = await Erfassen(db, projektId); (s.Name, s.Benutzer, s.ZeitUtc) = (name, n.Name, zeitUtc ?? s.ZeitUtc);
        db.Add(s); await db.SaveChangesAsync();
        melder.Melden(projektId, null, n.Name);
        return s.Id;
    }

    public async Task StandLoeschenAsync(Nutzer n, int projektId, int id)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        if (!(await LesenPruefen(db, n, projektId)).Verwalten) throw new KeinZugriffException();
        if (await db.Projektstaende.Where(s => s.Id == id && s.ProjektId == projektId).ExecuteDeleteAsync() == 0) throw new NichtGefundenException();
        melder.Melden(projektId, null, n.Name);
    }

    /// <summary>
    /// Speichert je Projekt höchstens einen Stand am Tag und nur, wenn sich seit dem letzten etwas geändert hat.
    /// Selbst gespeicherte Stände bleiben 60 Tage vollständig, danach der letzte je Monat. Benannte bleiben immer.
    /// </summary>
    public async Task<int> StaendeAutomatischAsync(DateTime jetztUtc)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        var neu = 0; var heute = jetztUtc.ToLocalTime().Date;
        foreach (var p in await db.Projekte.Select(p => p.Id).ToListAsync())
        {
            var letzter = await db.Projektstaende.Where(s => s.ProjektId == p).MaxAsync(s => (DateTime?)s.ZeitUtc);
            // Erst am Folgetag, damit ein Stand einen abgeschlossenen Arbeitstag zeigt
            var grenze = heute.ToUniversalTime();
            if (letzter >= grenze || !await db.Protokoll.AnyAsync(x => x.ProjektId == p && x.ZeitUtc < grenze && (letzter == null || x.ZeitUtc > letzter))) continue;
            var s = await Erfassen(db, p); s.ZeitUtc = jetztUtc; db.Add(s); await db.SaveChangesAsync(); db.ChangeTracker.Clear(); neu++;
            var alt = await db.Projektstaende.Where(x => x.ProjektId == p && x.Name == null && x.ZeitUtc < jetztUtc.AddDays(-60)).Select(x => new { x.Id, x.ZeitUtc }).ToListAsync();
            var weg = alt.GroupBy(x => (x.ZeitUtc.Year, x.ZeitUtc.Month)).SelectMany(g => g.OrderByDescending(x => x.ZeitUtc).Skip(1)).Select(x => x.Id).ToList();
            if (weg.Count > 0) await db.Projektstaende.Where(x => weg.Contains(x.Id)).ExecuteDeleteAsync();
        }
        return neu;
    }

    /// <summary>Vollständige Daten mit Preisen; das Recht dazu prüft der Aufrufer.</summary>
    private static async Task<Projektdaten> Gesamt(RaumbuchKontext db, int projektId)
    {
        var p = await db.Projekte.AsNoTracking().Include(x => x.Preise).Include(x => x.Gebaeude).ThenInclude(g => g.Raumeinheiten).ThenInclude(e => e.Ausstattungen).AsSplitQuery().FirstOrDefaultAsync(x => x.Id == projektId) ?? throw new NichtGefundenException();
        var raeume = await Vollstaendig(db.Raeume.Where(r => r.Gebaeude!.ProjektId == projektId)).ToListAsync();
        var tueren = await db.Tueren.AsNoTrackingWithIdentityResolution().AsSplitQuery().Include(t => t.Gebaeude).Include(t => t.Seiten).ThenInclude(s => s.Wand!).ThenInclude(w => w.Raum).Where(t => t.Gebaeude!.ProjektId == projektId).ToListAsync();
        return new(p, raeume, tueren, new(await db.Katalog.AsNoTracking().ToListAsync()), true);
    }

    private static async Task<Projektstand> Erfassen(RaumbuchKontext db, int projektId)
    {
        var d = await Gesamt(db, projektId); var b = Kostenrechnung.Berechnen(d);
        return new()
        {
            ProjektId = projektId, ZeitUtc = DateTime.UtcNow, Raeume = d.Raeume.Count, Flaeche = d.Raeume.Sum(r => r.Flaeche ?? 0), Einzelkosten = b.Summe.Einzelkosten, Netto = b.Summe.Netto, Brutto = b.Summe.Brutto,
            Inhalt = new() { Daten = Entwicklung.Erfassen(d, b).Packen() }
        };
    }
}
