using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;
using Microsoft.EntityFrameworkCore;

namespace HubeSoft.Raumbuch.Daten;

/// <summary>Ausschreibungen: eingefrorene Leistungsverzeichnisse. Sie enthalten die eigenen Preise und brauchen durchweg das Kostenrecht.</summary>
public sealed partial class Raumbuchdienst
{
    private static async Task<Rechte> KostenPruefen(RaumbuchKontext db, Nutzer n, int projektId) =>
        await LesenPruefen(db, n, projektId) is { Kosten: true } r ? r : throw new KeinZugriffException();

    /// <summary>Neueste zuerst, ohne Positionen.</summary>
    public async Task<List<Ausschreibung>> AusschreibungenAsync(Nutzer n, int projektId)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        await KostenPruefen(db, n, projektId);
        return await db.Ausschreibungen.AsNoTracking().Where(a => a.ProjektId == projektId).OrderByDescending(a => a.ZeitUtc).ThenByDescending(a => a.Id).ToListAsync();
    }

    public async Task<(Ausschreibung Kopf, List<Leistungsgruppe> Gruppen)> AusschreibungAsync(Nutzer n, int projektId, int id)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        await KostenPruefen(db, n, projektId);
        var a = await db.Ausschreibungen.AsNoTracking().Include(x => x.Inhalt).FirstOrDefaultAsync(x => x.Id == id && x.ProjektId == projektId) ?? throw new NichtGefundenException();
        return (a, Packung.Entpacken<List<Leistungsgruppe>>(a.Inhalt!.Daten) ?? []);
    }

    /// <summary>Friert die heutigen Mengen, Texte und Preise der gewählten Gewerke ein („“ = ohne Zuordnung).</summary>
    public async Task<int> AusschreibungAnlegenAsync(Nutzer n, int projektId, string name, IReadOnlyCollection<string> gewerke)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        if (!(await KostenPruefen(db, n, projektId)).KostenAendern) throw new KeinZugriffException();
        name = name.Trim();
        if (name.Length is 0) throw new PruefException([new("Name", "Pruef_Pflicht")]);
        if (name.Length > 60) throw new PruefException([new("Name", "Pruef_Laenge", 60)]);
        var d = await Gesamt(db, projektId); var gruppen = Leistungsverzeichnis.Von(Kostenrechnung.Berechnen(d), d.Werte, gewerke);
        if (gruppen.Count == 0) throw new PruefException([new("", "Pruef_KeineLeistungen")]);
        var a = new Ausschreibung
        {
            ProjektId = projektId, ZeitUtc = DateTime.UtcNow, Benutzer = n.Name, Name = name, Kennung = Guid.NewGuid().ToString("N"),
            Positionen = gruppen.Sum(g => g.Positionen.Count), Inhalt = new() { Daten = Packung.Packen(gruppen) }
        };
        db.Add(a); await db.SaveChangesAsync();
        melder.Melden(projektId, null, n.Name);
        return a.Id;
    }

    public async Task AusschreibungLoeschenAsync(Nutzer n, int projektId, int id)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        if (!(await LesenPruefen(db, n, projektId)).Verwalten) throw new KeinZugriffException();
        if (await db.Ausschreibungen.Where(a => a.Id == id && a.ProjektId == projektId).ExecuteDeleteAsync() == 0) throw new NichtGefundenException();
        melder.Melden(projektId, null, n.Name);
    }
}
