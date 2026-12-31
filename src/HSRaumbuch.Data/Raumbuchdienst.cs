using System.Linq.Expressions;
using System.Globalization;
using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;
using Microsoft.EntityFrameworkCore;

namespace HubeSoft.Raumbuch.Daten;

/// <summary>
/// Einziger Zugang zu den Fachdaten. Jede Methode prüft die Rechte selbst; die Oberfläche blendet nur aus.
/// </summary>
public sealed partial class Raumbuchdienst(IDbContextFactory<RaumbuchKontext> fabrik, Aenderungsmelder melder, Modellablage? modelle = null)
{
    // ---------- Rechte ----------

    public async Task<Rechte> RechteAsync(Nutzer n, int projektId)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        return await Rechte(db, n, projektId);
    }

    public async Task<bool> IstAdminAsync(Nutzer n)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        return await IstAdmin(db, n);
    }

    private static Task<bool> IstAdmin(RaumbuchKontext db, Nutzer n) => db.Users.AnyAsync(u => u.Id == n.Id && u.Aktiv && u.IstAdmin);

    private static async Task<Rechte> Rechte(RaumbuchKontext db, Nutzer n, int projektId)
    {
        var u = await db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == n.Id && x.Aktiv);
        if (u is null) return new(false, null, Fachbereich.Keiner);
        var r = await db.Projektrollen.AsNoTracking().FirstOrDefaultAsync(x => x.BenutzerId == n.Id && x.ProjektId == projektId);
        return new(u.IstAdmin, r?.Rolle, r?.Fachbereiche ?? Fachbereich.Keiner, r?.Kosten ?? false);
    }

    /// <summary>Leert Kostenangaben, bevor ein Satz ohne Kostenrecht den Dienst verlässt.</summary>
    private static void Verdecken(Rechte r, IEnumerable<Datensatz> saetze)
    {
        if (r.Kosten) return;
        foreach (var s in saetze) foreach (var f in Feld.Von(s.GetType())) if (f.Angaben.Kosten) f.Schreiben(s, null);
    }
    private static void Verdecken(Rechte r, IEnumerable<Raum> raeume) { if (!r.Kosten) foreach (var x in raeume) Verdecken(r, x.Ausstattungen.SelectMany(a => a.Wartungen).Concat(x.Brandmelder.SelectMany(b => b.Wartungen))
        .Concat(x.Waende.SelectMany(w => w.Heizkoerper.SelectMany(h => h.Wartungen).Concat(w.Tuerseiten.SelectMany(s => s.Tuer?.Wartungen ?? []))))); }

    private static async Task<Rechte> LesenPruefen(RaumbuchKontext db, Nutzer n, int projektId)
    {
        var r = await Rechte(db, n, projektId);
        return r.Lesen ? r : throw new KeinZugriffException();
    }

    // ---------- Lesen ----------

    public async Task<List<Projekt>> ProjekteAsync(Nutzer n)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        var admin = await IstAdmin(db, n);
        var l = await db.Projekte.AsNoTracking().Where(p => admin ||
                db.Projektrollen.Any(r => r.ProjektId == p.Id && r.BenutzerId == n.Id) && db.Users.Any(u => u.Id == n.Id && u.Aktiv))
            .OrderBy(p => p.Name).ToListAsync();
        if (!admin) foreach (var p in l) Verdecken(await Rechte(db, n, p.Id), [p]);
        return l;
    }

    private static List<Preisposition> Ordnen(List<Preisposition> l) => [.. l.OrderBy(p => p.Bauteilart).ThenBy(p => p.Schluessel, Nummern.Natuerlich).ThenBy(p => p.Bezeichnung, Nummern.Natuerlich)];

    /// <summary>Zentrale Preisliste: für Administratoren und für alle, die in einem Projekt Preise ändern dürfen.</summary>
    public async Task<List<Preisposition>> ZentralpreiseAsync(Nutzer n, int? projektId = null)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        if (!(projektId is { } p ? (await Rechte(db, n, p)).KostenAendern : await IstAdmin(db, n))) throw new KeinZugriffException();
        return Ordnen(await db.Preise.AsNoTracking().Where(x => x.ProjektId == null).ToListAsync());
    }

    /// <summary>Projekt mit Gebäuden, Geschossen, Bereichen, Raumeinheiten samt gemeinsamer Ausstattung, Raumtypen und Raumköpfen (ohne Raumteile) für Baum und Grunddaten.</summary>
    public async Task<Projekt> ProjektAsync(Nutzer n, int projektId)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        var recht = await LesenPruefen(db, n, projektId);
        var p = await db.Projekte.AsNoTracking().AsSplitQuery().Include(x => x.Raumtypen).Include(x => x.Bedarfe).Include(x => x.Merkmale)
            .Include(x => x.Gebaeude).ThenInclude(g => g.Geschosse)
            .Include(x => x.Gebaeude).ThenInclude(g => g.Bereiche)
            .Include(x => x.Gebaeude).ThenInclude(g => g.Raumeinheiten).ThenInclude(e => e.Ausstattungen).ThenInclude(a => a.Wartungen)
            .Include(x => x.Gebaeude).ThenInclude(g => g.Raeume)
            .FirstOrDefaultAsync(x => x.Id == projektId) ?? throw new NichtGefundenException();
        p.Gebaeude = [.. p.Gebaeude.OrderBy(g => g.Kurz, Nummern.Natuerlich)];
        p.Raumtypen = [.. p.Raumtypen.OrderBy(t => t.Name, Nummern.Natuerlich)];
        p.Merkmale = [.. Eigenmerkmale.Geordnet(p.Merkmale)];
        if (recht.Kosten) p.Preise = Ordnen(await db.Preise.AsNoTracking().Where(x => x.ProjektId == projektId).ToListAsync());
        Verdecken(recht, [p, .. p.Raumtypen, .. p.Gebaeude.SelectMany(g => g.Raumeinheiten).SelectMany(e => e.Ausstattungen).SelectMany(a => a.Wartungen)]);
        foreach (var b in p.Bedarfe) { b.Raumtyp = p.Raumtypen.First(t => t.Id == b.RaumtypId); b.Gebaeude = p.Gebaeude.FirstOrDefault(g => g.Id == b.GebaeudeId); }
        p.Bedarfe = [.. p.Bedarfe.OrderBy(b => b.Raumtyp!.Name, Nummern.Natuerlich).ThenBy(b => b.Gebaeude?.Kurz, Nummern.Natuerlich)];
        foreach (var g in p.Gebaeude)
        {
            g.Geschosse = [.. g.Geschosse.OrderBy(x => x.HoehenlageMm).ThenBy(x => x.Kurz, Nummern.Natuerlich)];
            g.Bereiche = [.. g.Bereiche.OrderBy(x => x.Kurz, Nummern.Natuerlich)];
            g.Raeume = [.. g.Raeume.OrderBy(x => x.Nummer, Nummern.Natuerlich)];
            g.Raumeinheiten = [.. g.Raumeinheiten.OrderBy(x => x.Kurz, Nummern.Natuerlich)];
            foreach (var a in g.Raumeinheiten.SelectMany(e => e.Ausstattungen)) a.Wartungen = [.. a.Wartungen.OrderByDescending(w => w.Datum)];
        }
        return p;
    }

    private static IQueryable<Raum> Vollstaendig(IQueryable<Raum> q) => q.AsNoTrackingWithIdentityResolution().AsSplitQuery()
        .Include(r => r.Gebaeude!).ThenInclude(g => g.Projekt)
        .Include(r => r.Geschoss).Include(r => r.Bereich).Include(r => r.Raumeinheit).Include(r => r.Raumtyp)
        .Include(r => r.Waende).ThenInclude(w => w.Fenster)
        .Include(r => r.Waende).ThenInclude(w => w.Tuerseiten).ThenInclude(s => s.Tuer!).ThenInclude(t => t.Wartungen)
        .Include(r => r.Waende).ThenInclude(w => w.Heizkoerper).ThenInclude(h => h.Wartungen)
        .Include(r => r.Waende).ThenInclude(w => w.Sanitaerobjekte)
        .Include(r => r.Waende).ThenInclude(w => w.Medienanschluesse)
        .Include(r => r.Leuchten).Include(r => r.Elektroanschluesse).Include(r => r.Datenanschluesse).Include(r => r.Brandmelder).ThenInclude(b => b.Wartungen)
        .Include(r => r.Entwaesserungen).Include(r => r.Entnahmestellen)
        .Include(r => r.Ausstattungen).ThenInclude(a => a.Wartungen).Include(r => r.Anhaenge)
        .Include(r => r.Staende).Include(r => r.Maengel).Include(r => r.Pruefergebnisse);

    private static void Ordnen(Raum r)
    {
        r.Waende = [.. r.Waende.OrderBy(w => w.Nummer, Nummern.Natuerlich)];
        foreach (var w in r.Waende)
        {
            w.Fenster = [.. w.Fenster.OrderBy(f => f.Nummer, Nummern.Natuerlich)];
            w.Tuerseiten = [.. w.Tuerseiten.OrderBy(s => s.Tuer?.Nummer, Nummern.Natuerlich)];
        }
        r.Maengel = [.. r.Maengel.OrderBy(m => m.Nummer)];
        foreach (var m in r.Maengel) m.Fotos = [.. r.Anhaenge.Where(a => a.MangelId == m.Id).OrderBy(a => a.Id)];
        foreach (var a in r.Ausstattungen) a.Wartungen = [.. a.Wartungen.OrderByDescending(w => w.Datum)];
        foreach (var a in r.Brandmelder) a.Wartungen = [.. a.Wartungen.OrderByDescending(w => w.Datum)];
        foreach (var a in r.Waende.SelectMany(w => w.Heizkoerper)) a.Wartungen = [.. a.Wartungen.OrderByDescending(w => w.Datum)];
    }

    public async Task<Raum> RaumAsync(Nutzer n, int raumId)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        var projekt = await db.Raeume.Where(r => r.Id == raumId).Select(r => (int?)r.Gebaeude!.ProjektId).FirstOrDefaultAsync() ?? throw new NichtGefundenException();
        var recht = await LesenPruefen(db, n, projekt);
        var raum = await Vollstaendig(db.Raeume.Where(r => r.Id == raumId)).FirstOrDefaultAsync() ?? throw new NichtGefundenException();
        Ordnen(raum); Verdecken(recht, [raum]); if (raum.Raumtyp is { } typ) Verdecken(recht, new[] { typ }); Verdecken(recht, new[] { raum.Gebaeude!.Projekt! });
        return raum;
    }

    /// <summary>Alle Räume eines Projekts mit sämtlichen Teilen, für Listen und Ausgaben.</summary>
    public async Task<List<Raum>> RaeumeAsync(Nutzer n, int projektId, IReadOnlyCollection<int>? nur = null)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        var recht = await LesenPruefen(db, n, projektId);
        var q = db.Raeume.Where(r => r.Gebaeude!.ProjektId == projektId);
        if (nur is not null) q = q.Where(r => nur.Contains(r.Id));
        var liste = await Vollstaendig(q).ToListAsync();
        foreach (var r in liste) Ordnen(r);
        Verdecken(recht, liste); Verdecken(recht, liste.Select(r => r.Raumtyp).OfType<Raumtyp>().Cast<Datensatz>().Concat(liste.Select(r => r.Gebaeude!.Projekt!)));
        return [.. liste.OrderBy(r => r.Gebaeude!.Kurz, Nummern.Natuerlich).ThenBy(r => r.Nummer, Nummern.Natuerlich)];
    }

    public async Task<List<Tuer>> TuerenAsync(Nutzer n, int projektId)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        var recht = await LesenPruefen(db, n, projektId);
        var l = await db.Tueren.AsNoTrackingWithIdentityResolution().AsSplitQuery().Include(t => t.Gebaeude).Include(t => t.Wartungen.OrderByDescending(w => w.Datum))
            .Include(t => t.Seiten).ThenInclude(s => s.Wand!).ThenInclude(w => w.Raum).Where(t => t.Gebaeude!.ProjektId == projektId).ToListAsync();
        Verdecken(recht, l.SelectMany(t => t.Wartungen));
        return [.. l.OrderBy(t => t.Gebaeude!.Kurz, Nummern.Natuerlich).ThenBy(t => t.Nummer, Nummern.Natuerlich)];
    }

    /// <summary>Alle Bauteile mit Wartungs- oder Spülintervall, ohne die übrigen Raumdaten (Grundlage für Fristen).</summary>
    public async Task<List<Datensatz>> FristbauteileAsync(Nutzer n, int projektId)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        var recht = await LesenPruefen(db, n, projektId);
        var l = new List<Datensatz>();
        l.AddRange(await db.Ausstattungen.AsNoTracking().Include(x => x.Wartungen).Include(x => x.Raum!).ThenInclude(r => r.Gebaeude).Include(x => x.Raumeinheit!).ThenInclude(e => e.Gebaeude)
            .Where(x => x.WartungsintervallTage != null && (x.Raum!.Gebaeude!.ProjektId == projektId || x.Raumeinheit!.Gebaeude!.ProjektId == projektId)).ToListAsync());
        l.AddRange(await db.Set<Brandmelder>().AsNoTracking().Include(x => x.Wartungen).Include(x => x.Raum!).ThenInclude(r => r.Gebaeude).Where(x => x.WartungsintervallTage != null && x.Raum!.Gebaeude!.ProjektId == projektId).ToListAsync());
        l.AddRange(await db.Set<Heizkoerper>().AsNoTracking().Include(x => x.Wartungen).Include(x => x.Wand!).ThenInclude(w => w.Raum!).ThenInclude(r => r.Gebaeude).Where(x => x.WartungsintervallTage != null && x.Wand!.Raum!.Gebaeude!.ProjektId == projektId).ToListAsync());
        l.AddRange(await db.Tueren.AsNoTracking().AsSplitQuery().Include(x => x.Wartungen).Include(x => x.Gebaeude).Include(x => x.Seiten).ThenInclude(s => s.Wand!).ThenInclude(w => w.Raum).Where(x => x.WartungsintervallTage != null && x.Gebaeude!.ProjektId == projektId).ToListAsync());
        Verdecken(recht, l.OfType<IWartbar>().SelectMany(x => x.Wartungen));
        l.AddRange(await db.Set<Entnahmestelle>().AsNoTracking().Include(x => x.Raum!).ThenInclude(r => r.Gebaeude).Where(x => x.SpuelintervallTage != null && x.Raum!.Gebaeude!.ProjektId == projektId).ToListAsync());
        return l;
    }

    /// <summary>Trägt für mehrere Bauteile eine erledigte Wartung ein, bei Entnahmestellen die Spülung. Ganz oder gar nicht.</summary>
    public async Task FristenErledigtAsync(Nutzer n, IReadOnlyList<Datensatz> bauteile, Wartung angaben)
    {
        if (angaben.Datum > DateOnly.FromDateTime(DateTime.Today)) throw new PruefException([new(nameof(Wartung.Datum), "Pruef_Zukunft")]);
        var saetze = new List<Datensatz>();
        foreach (var b in bauteile)
        {
            if (b is Entnahmestelle e)
            {
                var k = (Entnahmestelle)Klon(e);
                if (!(k.LetzteSpuelung >= angaben.Datum)) { k.LetzteSpuelung = angaben.Datum; saetze.Add(k); }
                continue;
            }
            var w = Wartung.Fuer(b);
            (w.Datum, w.Beschreibung, w.Firma, w.Verantwortlich) = (angaben.Datum, angaben.Beschreibung, angaben.Firma, angaben.Verantwortlich);
            saetze.Add(w);
        }
        if (saetze.Count > 0) await AlleSpeichernAsync(n, saetze);
    }

    /// <summary>Neueste zuerst. Der Zeitraum gilt in Ortszeit, beide Tage eingeschlossen.</summary>
    public async Task<List<Protokolleintrag>> ProtokollAsync(Nutzer n, int projektId, int? raumId, int anzahl = 300, DateOnly? von = null, DateOnly? bis = null)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        var recht = await LesenPruefen(db, n, projektId);
        var q = db.Protokoll.AsNoTracking().Where(p => p.ProjektId == projektId && (raumId == null || p.RaumId == raumId));
        if (von is { } v) { var ab = v.ToDateTime(TimeOnly.MinValue, DateTimeKind.Local).ToUniversalTime(); q = q.Where(p => p.ZeitUtc >= ab); }
        if (bis is { } b) { var vor = b.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Local).ToUniversalTime(); q = q.Where(p => p.ZeitUtc < vor); }
        if (!recht.Kosten) q = q.Where(p => p.Art != nameof(Preisposition));
        if (!recht.Kosten) foreach (var (art, feld) in Kostenfelder) q = q.Where(p => p.Art != art || p.Feld != feld);
        return await q.OrderByDescending(p => p.Id).Take(anzahl).ToListAsync();
    }

    private static readonly (string Art, string Feld)[] Kostenfelder = [.. typeof(Datensatz).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(Datensatz)))
        .SelectMany(t => Feld.Von(t).Where(f => f.Angaben.Kosten).Select(f => (t.Name, f.Name)))];

    public async Task<Anhang> AnhangAsync(Nutzer n, int id)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        var a = await db.Anhaenge.AsNoTracking().Include(x => x.Inhalt).Include(x => x.Raum!).ThenInclude(r => r.Gebaeude).FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new NichtGefundenException();
        await LesenPruefen(db, n, a.Raum!.Gebaeude!.ProjektId);
        return a;
    }

    /// <summary>Fotos zu Mängeln für die Ausgabe, höchstens <paramref name="jeMangel"/> je Mangel.</summary>
    public async Task<ILookup<int, byte[]>> MangelfotosAsync(Nutzer n, int projektId, IReadOnlyCollection<int> maengel, int jeMangel = 4)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        await LesenPruefen(db, n, projektId);
        var l = await db.Anhaenge.AsNoTracking().Where(a => a.MangelId != null && maengel.Contains(a.MangelId.Value) && a.Mangel!.ProjektId == projektId).OrderBy(a => a.Id).Select(a => new { a.Id, Mangel = a.MangelId!.Value }).ToListAsync();
        var ids = l.GroupBy(a => a.Mangel).SelectMany(g => g.Take(jeMangel)).ToDictionary(a => a.Id, a => a.Mangel);
        var fotos = new List<(int, byte[])>();
        foreach (var teil in ids.Keys.Order().Chunk(500))
            fotos.AddRange((await db.Set<AnhangInhalt>().AsNoTracking().Where(i => teil.Contains(i.AnhangId)).OrderBy(i => i.AnhangId).ToListAsync()).Select(i => (ids[i.AnhangId], i.Daten)));
        return fotos.ToLookup(x => x.Item1, x => x.Item2);
    }

    public async Task<List<Katalogeintrag>> KatalogAsync()
    {
        await using var db = await fabrik.CreateDbContextAsync();
        return await db.Katalog.AsNoTracking().OrderBy(k => k.Art).ThenBy(k => k.Sortierung).ThenBy(k => k.TextDe).ToListAsync();
    }

    // ---------- Schreiben ----------

    public Task SpeichernAsync(Nutzer n, Datensatz satz) => AlleSpeichernAsync(n, [satz]);

    /// <summary>
    /// Speichert mehrere Sätze ganz oder gar nicht. Neue Sätze erhalten ihre Id; ein Satz darf auf einen
    /// vorher in derselben Liste angelegten verweisen (Navigation Gebaeude, Geschoss, Bereich, Raumeinheit, Raum, Wand, Tuer, Ausstattung).
    /// </summary>
    public async Task AlleSpeichernAsync(Nutzer n, IReadOnlyList<Datensatz> saetze)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        // Schreibtransaktionen laufen bei SQLite nacheinander; Prüfungen gelten daher bis zum Commit
        await using var tx = await db.Database.BeginTransactionAsync();
        var meldungen = new HashSet<(int, int?)>();
        var stand = saetze.Select(s => (s, s.Id, s.Version)).ToList();
        // Nur Verweise auf Sätze derselben Liste übernehmen: Geladene Räume tragen sonst ihr altes Geschoss, obwohl der Nutzer es geändert hat
        var mit = saetze.Where(s => s is Gebaeude or Geschoss or Bereich or Raumeinheit).ToHashSet(ReferenceEqualityComparer.Instance);
        void Struktur(Datensatz s)
        {
            if (s is Raum { Gebaeude: { } rg } r1 && mit.Contains(rg)) r1.GebaeudeId = rg.Id;
            if (s is Raum { Geschoss: { } re } r2 && mit.Contains(re)) r2.GeschossId = re.Id;
            if (s is Raum { Bereich: { } rb } r3 && mit.Contains(rb)) r3.BereichId = rb.Id;
            if (s is Raum { Raumeinheit: { } ru } r4 && mit.Contains(ru)) r4.RaumeinheitId = ru.Id;
            if (s is Geschoss { Gebaeude: { } eg } e && mit.Contains(eg)) e.GebaeudeId = eg.Id;
            if (s is Bereich { Gebaeude: { } bg } b && mit.Contains(bg)) b.GebaeudeId = bg.Id;
            if (s is Raumeinheit { Gebaeude: { } ug } u && mit.Contains(ug)) u.GebaeudeId = ug.Id;
        }
        try
        {
            foreach (var s in saetze) { Struktur(s); meldungen.Add(await Speichern(db, n, s)); }
            await tx.CommitAsync();
        }
        catch
        {
            foreach (var (s, id, v) in stand) { s.Id = id; s.Version = v; }

            throw;
        }
        foreach (var (p, r) in meldungen) melder.Melden(p, r, n.Name);
    }

    private static async Task<(int Projekt, int? Raum)> Speichern(RaumbuchKontext db, Nutzer n, Datensatz satz)
    {
        VerweiseUebernehmen(satz);
        foreach (var f in Feld.Von(satz.GetType()).Where(f => f.Typ == typeof(string)))
            if (f.Lesen(satz) is string t) f.Schreiben(satz, t.Trim() is { Length: > 0 } x ? x : f.Angaben.Pflicht ? "" : null);
        if (satz is Merkmaldefinition { Id: 0 } md && string.IsNullOrEmpty(md.Kennung)) md.Kennung = Eigenmerkmale.Kennung(md.Name);
        var fehler = Pruefung.Pruefen(satz);
        if (fehler.Count > 0) throw new PruefException(fehler) { Satz = satz };

        var typ = satz.GetType();
        Datensatz ziel; var neu = satz.Id == 0; Rechte recht;
        var aenderungen = new List<(string Feld, object? Alt, object? Neu)>();
        if (neu)
        {
            ziel = (Datensatz)Activator.CreateInstance(typ)!;
            recht = await RechtPruefen(db, n, satz, null);
            if (satz is IGewerkteil) await Bauregeln(db, n, recht, satz, null);
        }
        else
        {
            ziel = (Datensatz?)await db.FindAsync(typ, satz.Id) ?? throw new NichtGefundenException();
            await db.Entry(ziel).ReloadAsync();
            if (db.Entry(ziel).State == EntityState.Detached) throw new NichtGefundenException();
            recht = await Rechte(db, n, (await Ort(db, ziel)).Projekt);
            if (!recht.Lesen || ziel is Preisposition && !recht.Kosten) throw new KeinZugriffException(); // auch der Konflikthinweis zeigt Daten
            if (ziel.Version != satz.Version) throw Konflikt(recht, ziel);
            if (satz is IGewerkteil) { await RechtPruefen(db, n, ziel, null); await RechtPruefen(db, n, satz, null); await Bauregeln(db, n, recht, satz, ziel); }
        }
        // Ohne Kostenrecht kommen Kostenfelder leer an: gespeicherte Werte bleiben, gesetzte werden abgelehnt
        var spalten = Spalten(typ).ToList();
        if (!recht.Kosten)
        {
            var kosten = Feld.Von(typ).Where(f => f.Angaben.Kosten).ToList();
            if (kosten.Any(f => f.Lesen(satz) is { } w && !Equals(w, f.Lesen(ziel)))) throw new KeinZugriffException();
            spalten.RemoveAll(p => kosten.Any(f => f.Name == p.Name));
        }

        foreach (var p in spalten)
        {
            var (alt, wert) = (p.GetValue(ziel), p.GetValue(satz));
            if (!neu && !Equals(alt, wert)) aenderungen.Add((p.Name, alt, wert));
        }
        IReadOnlyList<Merkmaldefinition> merkmale = [];
        if (satz is IMerkmaltraeger mt && ((IMerkmaltraeger)ziel).Zusatzwerte != mt.Zusatzwerte)
        {
            // Eigene Merkmale gelten einzeln: Rechte, Prüfung und Verlauf je Wert statt für die ganze Spalte
            merkmale = await MerkmaleAsync(db, (await Ort(db, satz)).Projekt); var falsch = new List<Pruefmeldung>();
            aenderungen.RemoveAll(a => a.Feld == nameof(IMerkmaltraeger.Zusatzwerte));
            foreach (var (k, alt, wert) in Eigenmerkmale.Unterschiede(((IMerkmaltraeger)ziel).Zusatzwerte, mt.Zusatzwerte))
            {
                var m = merkmale.FirstOrDefault(x => x.Kennung == k);
                if ((m is null ? new(Eigenmerkmale.Vorsatz + k, "Pruef_Ungueltig") : Eigenmerkmale.Pruefen(m, wert)) is { } f) falsch.Add(f);
                if (!neu) aenderungen.Add((Eigenmerkmale.Vorsatz + k, alt, wert));
            }
            if (falsch.Count > 0) throw new PruefException(falsch) { Satz = satz };
        }
        if (!neu)
        {
            if (aenderungen.Count == 0) return await Ort(db, ziel);
            if (!recht.Admin && Feld.Von(typ).Any(f => f.Angaben.NurAdmin && aenderungen.Any(a => a.Feld == f.Name))) throw new KeinZugriffException();
            await RechtPruefen(db, n, ziel, aenderungen.Select(a => a.Feld).ToList(), merkmale);
            await RechtPruefen(db, n, satz, aenderungen.Select(a => a.Feld).ToList(), merkmale);
        }
        await BezuegePruefen(db, satz);
        foreach (var p in spalten) p.SetValue(ziel, p.GetValue(satz));
        if (neu && ziel is Anhang anhang)
        {
            var daten = (satz as Anhang)?.Inhalt?.Daten; if (daten is not null) anhang.Inhalt = new() { Daten = daten };
            anhang.Inhaltstyp = Bildformat.Erkennen(daten) ?? "application/octet-stream"; // nie die Angabe des Browsers
        }

        ziel.Version++; ziel.GeaendertUtc = DateTime.UtcNow; ziel.GeaendertVon = n.Name;
        if (neu) db.Add(ziel);
        await db.SaveChangesAsync();

        var ort = await Ort(db, ziel); await FuerTitel(db, ziel);
        void Eintrag(Aktion a, string? feld, object? alt, object? wert) => db.Protokoll.Add(new()
        {
            ZeitUtc = ziel.GeaendertUtc, Benutzer = n.Name, ProjektId = ort.Projekt is 0 ? null : ort.Projekt, RaumId = ort.Raum, Art = typ.Name, DatensatzId = ziel.Id,
            Titel = Titel(ziel), Aktion = a, Feld = feld, Alt = Text(feld, alt), Neu = Text(feld, wert)
        });
        // Koordinaten sagen im Verlauf niemandem etwas
        static string? Text(string? feld, object? w) => feld is nameof(Raum.Umriss) or nameof(Raum.Lage) ? w is null ? null : "✓" : AlsText(w);
        if (neu) Eintrag(Aktion.Angelegt, null, null, null);
        else foreach (var a in aenderungen) Eintrag(Aktion.Geaendert, a.Feld, a.Alt, a.Neu);
        await db.SaveChangesAsync();
        satz.Id = ziel.Id; satz.Version = ziel.Version; satz.GeaendertUtc = ziel.GeaendertUtc; satz.GeaendertVon = ziel.GeaendertVon;
        db.ChangeTracker.Clear();
        return ort;
    }

    private static Task<List<Merkmaldefinition>> MerkmaleAsync(RaumbuchKontext db, int projekt) => db.Merkmale.AsNoTracking().Where(m => m.ProjektId == projekt).ToListAsync();

    /// <summary>Alle gespeicherten Werte eines eigenen Merkmals, an Räumen, Raumeinheiten und Raumtypen.</summary>
    private static async Task<List<object>> Merkmalwerte(RaumbuchKontext db, Merkmaldefinition m) => [.. (await db.Raeume.Where(r => r.Gebaeude!.ProjektId == m.ProjektId && r.Zusatzwerte != null).Select(r => r.Zusatzwerte).ToListAsync())
        .Concat(await db.Raumtypen.Where(t => t.ProjektId == m.ProjektId && t.Zusatzwerte != null).Select(t => t.Zusatzwerte).ToListAsync())
        .Concat(await db.Raumeinheiten.Where(e => e.Gebaeude!.ProjektId == m.ProjektId && e.Zusatzwerte != null).Select(e => e.Zusatzwerte).ToListAsync()).Select(j => Eigenmerkmale.Werte(j).GetValueOrDefault(m.Kennung)).OfType<object>()];

    private static Task<bool> Abgenommen(RaumbuchKontext db, int raum, string gewerk) => db.Raumstaende.AnyAsync(x => x.RaumId == raum && x.Gewerk == gewerk && x.Stand == Baustand.Abgenommen);

    /// <summary>
    /// Regeln für Stand, Mängel und Prüfpunkte. Sie gelten hier und nicht nur in der Oberfläche, weil die Abnahme als Nachweis dient.
    /// Bestimmt auch Nummern, Personen und den Wortlaut der Prüfpunkte.
    /// </summary>
    private static async Task Bauregeln(RaumbuchKontext db, Nutzer n, Rechte recht, Datensatz satz, Datensatz? vorher)
    {
        PruefException Fehler(string feld, string schluessel, params object?[] werte) => new([new(feld, schluessel, werte)]) { Satz = satz };
        void Abnahmerecht() { if (!recht.Abnehmen) throw new KeinZugriffException(); }
        var heute = DateOnly.FromDateTime(DateTime.Today);
        if (vorher is IGewerkteil v0) ((IGewerkteil)satz).RaumId = v0.RaumId; // Nachweise wandern nicht in andere Räume
        var raum = ((IGewerkteil)satz).RaumId;
        switch (satz)
        {
            case Raumstand s:
                var alt = (Raumstand?)vorher; var war = alt?.Stand ?? Baustand.Geplant;
                if (alt is not null) s.Gewerk = alt.Gewerk;
                if (await db.Raumstaende.AnyAsync(x => x.RaumId == raum && x.Gewerk == s.Gewerk && x.Id != s.Id)) throw Fehler(nameof(s.Gewerk), "Pruef_Doppelt");
                if (war == Baustand.Abgenommen)
                {
                    if (s.Stand == Baustand.Abgenommen) { if (Unterschiede(s, alt!).Count > 0) throw Fehler("", "Pruef_Abgenommen"); return; }
                    Abnahmerecht();
                    if (string.IsNullOrWhiteSpace(s.Ruecknahmegrund)) throw Fehler(nameof(s.Ruecknahmegrund), "Pruef_Pflicht");
                }
                else s.Ruecknahmegrund = alt?.Ruecknahmegrund;
                if (s.AusgefuehrtAm > heute) throw Fehler(nameof(s.AusgefuehrtAm), "Pruef_Zukunft");
                if (s.AbgenommenAm > heute) throw Fehler(nameof(s.AbgenommenAm), "Pruef_Zukunft");
                if (s.Stand == Baustand.Abgenommen)
                {
                    Abnahmerecht();
                    var nummer = await db.Raeume.Where(r => r.Id == raum).Select(r => r.Nummer).FirstAsync();
                    var offen = await db.Maengel.CountAsync(m => m.RaumId == raum && m.Gewerk == s.Gewerk && m.Wesentlich && m.Status != Mangelstatus.Geprueft);
                    if (offen > 0) throw Fehler("", "Pruef_OffeneMaengel", nummer, offen);
                    var punkte = await db.Katalog.CountAsync(k => k.Art == "Pruefpunkt" && k.Aktiv && k.Gewerk == s.Gewerk && !db.Pruefergebnisse.Any(e => e.RaumId == raum && e.Gewerk == s.Gewerk && e.Pruefpunkt == k.Schluessel));
                    if (punkte > 0) throw Fehler("", "Pruef_OffenePunkte", nummer, punkte);
                    s.AbgenommenAm ??= heute; s.AbgenommenVon = n.Name;
                }
                else (s.AbgenommenAm, s.AbgenommenVon) = (null, null);
                if (s.Stand == Baustand.Geplant) (s.AusgefuehrtAm, s.AusgefuehrtVon) = (null, null);
                else
                {
                    s.AusgefuehrtAm ??= s.AbgenommenAm ?? heute;
                    s.AusgefuehrtVon = war != Baustand.Geplant && alt!.AusgefuehrtAm == s.AusgefuehrtAm ? alt.AusgefuehrtVon : n.Name;
                    if (s.AbgenommenAm < s.AusgefuehrtAm) throw Fehler(nameof(s.AbgenommenAm), "Pruef_Zeitraum");
                }
                break;
            case Mangel m:
                if (vorher is Mangel a)
                {
                    (m.ProjektId, m.Nummer) = (a.ProjektId, a.Nummer);
                    if (a.Status == Mangelstatus.Geprueft || m.Status == Mangelstatus.Geprueft || a.Wesentlich && (!m.Wesentlich || m.Gewerk != a.Gewerk)) Abnahmerecht();
                }
                else
                {
                    if (m.Status == Mangelstatus.Geprueft) Abnahmerecht();
                    m.ProjektId = (await Ort(db, m)).Projekt;
                    var kreis = await db.Nummernkreise.FindAsync(m.ProjektId);
                    if (kreis is null) db.Add(kreis = new() { ProjektId = m.ProjektId });
                    m.Nummer = ++kreis.Letzte;
                }
                break;
            case Pruefergebnis p:
                if (vorher is Pruefergebnis b) (p.Gewerk, p.Pruefpunkt, p.TextDe, p.TextEn, p.TextEs, p.TextFr) = (b.Gewerk, b.Pruefpunkt, b.TextDe, b.TextEn, b.TextEs, b.TextFr);
                if (await Abgenommen(db, raum, p.Gewerk)) throw Fehler("", "Pruef_Abgenommen");
                if (vorher is null)
                {
                    if (await db.Pruefergebnisse.AsNoTracking().FirstOrDefaultAsync(x => x.RaumId == raum && x.Gewerk == p.Gewerk && x.Pruefpunkt == p.Pruefpunkt) is { } da) throw new KonfliktException(da); // ein anderer war schneller
                    var k = await db.Katalog.AsNoTracking().FirstOrDefaultAsync(x => x.Art == "Pruefpunkt" && x.Schluessel == p.Pruefpunkt && x.Gewerk == p.Gewerk) ?? throw Fehler(nameof(p.Pruefpunkt), "Pruef_Ungueltig");
                    (p.TextDe, p.TextEn, p.TextEs, p.TextFr) = (k.TextDe, k.TextEn, k.TextEs, k.TextFr);
                }
                break;
        }
    }

    /// <summary>Was beim Löschen mit entfernt wird (Art → Anzahl).</summary>
    public async Task<Dictionary<string, int>> LoeschvorschauAsync(Nutzer n, Type typ, int id)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        var satz = (Datensatz?)await db.FindAsync(typ, id) ?? throw new NichtGefundenException();
        var (projekt, _) = await Ort(db, satz);
        await LesenPruefen(db, n, projekt);
        var v = new Dictionary<string, int>();
        async Task Zaehlen<T>(IQueryable<T> q) where T : class { var c = await q.CountAsync(); if (c > 0) v[typeof(T).Name] = c; }
        IQueryable<Raum>? raeume = satz switch
        {
            Projekt p => db.Raeume.Where(r => r.Gebaeude!.ProjektId == p.Id),
            Gebaeude g => db.Raeume.Where(r => r.GebaeudeId == g.Id),
            Geschoss g => db.Raeume.Where(r => r.GeschossId == g.Id),
            Bereich b => db.Raeume.Where(r => r.BereichId == b.Id),
            Raum r => db.Raeume.Where(x => x.Id == r.Id),
            _ => null
        };
        if (satz is Projekt pr) { await Zaehlen(db.Gebaeude.Where(g => g.ProjektId == pr.Id)); await Zaehlen(db.Preise.Where(x => x.ProjektId == pr.Id)); await Zaehlen(db.Merkmale.Where(x => x.ProjektId == pr.Id)); await Zaehlen(db.Gebaeudemodelle.Where(x => x.ProjektId == pr.Id)); }
        if (satz is Projekt or Gebaeude or Raumtyp) await Zaehlen(db.Bedarfe.Where(b => satz is Projekt ? b.ProjektId == id : satz is Gebaeude ? b.GebaeudeId == id : b.RaumtypId == id));
        if (satz is Projekt or Gebaeude)
            await Zaehlen(satz is Projekt ? db.Tueren.Where(t => t.Gebaeude!.ProjektId == satz.Id) : db.Tueren.Where(t => t.GebaeudeId == satz.Id));
        IQueryable<Raumeinheit>? einheiten = satz switch { Projekt => db.Raumeinheiten.Where(e => e.Gebaeude!.ProjektId == id), Gebaeude => db.Raumeinheiten.Where(e => e.GebaeudeId == id), Raumeinheit => db.Raumeinheiten.Where(e => e.Id == id), _ => null };
        if (einheiten is not null && satz is not Raumeinheit) await Zaehlen(einheiten);
        if (satz is Raumeinheit) await Zaehlen(db.Ausstattungen.Where(a => a.RaumeinheitId == id));
        if (raeume is not null)
        {
            if (satz is not Raum) await Zaehlen(raeume);
            var ids = raeume.Select(r => r.Id);
            await Zaehlen(db.Waende.Where(w => ids.Contains(w.RaumId)));
            await Zaehlen(db.Set<Leuchte>().Where(w => ids.Contains(w.RaumId)));
            await Zaehlen(db.Set<Elektroanschluss>().Where(w => ids.Contains(w.RaumId)));
            await Zaehlen(db.Set<Datenanschluss>().Where(w => ids.Contains(w.RaumId)));
            await Zaehlen(db.Set<Brandmelder>().Where(w => ids.Contains(w.RaumId)));
            await Zaehlen(db.Set<Entwaesserung>().Where(w => ids.Contains(w.RaumId)));
            await Zaehlen(db.Set<Entnahmestelle>().Where(w => ids.Contains(w.RaumId)));
            await Zaehlen(satz is Projekt ? db.Ausstattungen.Where(w => w.Raum!.Gebaeude!.ProjektId == id || w.Raumeinheit!.Gebaeude!.ProjektId == id)
                : satz is Gebaeude ? db.Ausstattungen.Where(w => w.Raum!.GebaeudeId == id || w.Raumeinheit!.GebaeudeId == id) : db.Ausstattungen.Where(w => ids.Contains(w.RaumId!.Value)));
            await Zaehlen(db.Anhaenge.Where(w => ids.Contains(w.RaumId)));
            await Zaehlen(db.Raumstaende.Where(w => ids.Contains(w.RaumId)));
            await Zaehlen(db.Maengel.Where(w => ids.Contains(w.RaumId)));
            await Zaehlen(db.Pruefergebnisse.Where(w => ids.Contains(w.RaumId)));
        }
        if (satz is Mangel) await Zaehlen(db.Anhaenge.Where(a => a.MangelId == id));
        if (raeume is not null || satz is Wand)
        {
            var waende = satz is Wand ? db.Waende.Where(w => w.Id == satz.Id).Select(w => w.Id)
                : db.Waende.Where(w => raeume!.Select(r => r.Id).Contains(w.RaumId)).Select(w => w.Id);
            await Zaehlen(db.Fenster.Where(x => waende.Contains(x.WandId)));
            await Zaehlen(db.Tuerseiten.Where(x => waende.Contains(x.WandId)));
            await Zaehlen(db.Set<Heizkoerper>().Where(x => waende.Contains(x.WandId)));
            await Zaehlen(db.Set<Sanitaerobjekt>().Where(x => waende.Contains(x.WandId)));
            await Zaehlen(db.Set<Medienanschluss>().Where(x => waende.Contains(x.WandId)));
        }
        if (satz is Tuer) await Zaehlen(db.Tuerseiten.Where(s => s.TuerId == satz.Id));
        var wartungen = db.Set<Wartung>();
        if (raeume is not null)
        {
            var ids = raeume.Select(r => r.Id); int? geb = satz is Gebaeude ? id : null, pro = satz is Projekt ? id : null;
            await Zaehlen(wartungen.Where(w => ids.Contains(w.Ausstattung!.RaumId!.Value) || ids.Contains(w.Brandmelder!.RaumId) || ids.Contains(w.Heizkoerper!.Wand!.RaumId)
                || geb != null && (w.Tuer!.GebaeudeId == geb || w.Ausstattung!.Raumeinheit!.GebaeudeId == geb) || pro != null && (w.Tuer!.Gebaeude!.ProjektId == pro || w.Ausstattung!.Raumeinheit!.Gebaeude!.ProjektId == pro)));
        }
        else if (satz is Wand) await Zaehlen(wartungen.Where(w => w.Heizkoerper!.WandId == id));
        else if (satz is Raumeinheit) await Zaehlen(wartungen.Where(w => w.Ausstattung!.RaumeinheitId == id));
        else if (satz is IWartbar)
            await Zaehlen(satz switch { Ausstattung => wartungen.Where(w => w.AusstattungId == id), Heizkoerper => wartungen.Where(w => w.HeizkoerperId == id), Tuer => wartungen.Where(w => w.TuerId == id), _ => wartungen.Where(w => w.BrandmelderId == id) });
        return v;
    }

    public async Task LoeschenAsync(Nutzer n, Type typ, int id, int version)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        await using var tx = await db.Database.BeginTransactionAsync();
        var satz = (Datensatz?)await db.FindAsync(typ, id) ?? throw new NichtGefundenException();
        var recht = await RechtPruefen(db, n, satz, null);
        if (satz.Version != version) throw Konflikt(recht, satz);
        // Nachweise bleiben, solange eine Abnahme gilt; Mängel löscht nur, wer abnehmen darf
        if (satz is Raumstand { Stand: Baustand.Abgenommen } || satz is Pruefergebnis pe && await Abgenommen(db, pe.RaumId, pe.Gewerk) || satz is Raum && await db.Raumstaende.AnyAsync(x => x.RaumId == id && x.Stand == Baustand.Abgenommen))
            throw new PruefException([new("", "Pruef_Abgenommen")]);
        if (satz is Mangel && !recht.Abnehmen) throw new KeinZugriffException();
        if (satz is Merkmaldefinition mw && (await Merkmalwerte(db, mw)).Count is > 0 and var werte) throw new PruefException([new("", "Pruef_MerkmalBelegt", werte)]);
        // Geschosse, Bereiche und Raumeinheiten mit Räumen bleiben: Räume dürfen nicht nebenbei verschwinden
        if (satz is Geschoss && await db.Raeume.AnyAsync(r => r.GeschossId == id) || satz is Bereich && await db.Raeume.AnyAsync(r => r.BereichId == id)
            || satz is Raumeinheit && await db.Raeume.AnyAsync(r => r.RaumeinheitId == id))
            throw new PruefException([new("", "Pruef_NochRaeume")]);
        var ort = await Ort(db, satz); await FuerTitel(db, satz);
        db.Protokoll.Add(new()
        {
            ZeitUtc = DateTime.UtcNow, Benutzer = n.Name, ProjektId = ort.Projekt is 0 ? null : ort.Projekt, RaumId = ort.Raum, Art = typ.Name, DatensatzId = id, Titel = Titel(satz), Aktion = Aktion.Geloescht
        });
        if (satz is Projekt or Gebaeude)
        {
            // Räume zuerst, weil sie ihr Geschoss festhalten (Restrict)
            if (satz is Projekt) await db.Raeume.Where(r => r.Gebaeude!.ProjektId == id).ExecuteDeleteAsync();
            else await db.Raeume.Where(r => r.GebaeudeId == id).ExecuteDeleteAsync();
        }
        var dateien = satz is Projekt ? await db.Gebaeudemodelle.Where(m => m.ProjektId == id).Select(m => m.Kennung).ToListAsync() : [];
        db.Remove(satz);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        foreach (var k in dateien) modelle?.Loeschen(k);
        melder.Melden(ort.Projekt, ort.Raum, n.Name);
    }

    /// <summary>Ändert ein Feld in mehreren Sätzen (Sammeländerung), ganz oder gar nicht.</summary>
    public async Task<int> SammelaendernAsync(Nutzer n, Type typ, IReadOnlyCollection<int> ids, string feld, object? wert)
    {
        Feld? f;
        await using (var db = await fabrik.CreateDbContextAsync())
        {
            var erster = ids.Count > 0 && feld.StartsWith(Eigenmerkmale.Vorsatz, StringComparison.Ordinal) ? (Datensatz?)await db.FindAsync(typ, ids.First()) ?? throw new NichtGefundenException() : null;
            f = Eigenmerkmale.Finden(erster is null ? [] : await MerkmaleAsync(db, (await Ort(db, erster)).Projekt), typ, feld);
        }
        if (f is null || !f.Angaben.Kopierbar) throw new PruefException([new(feld, "Pruef_Ungueltig")]);
        var saetze = new List<Datensatz>();
        await using (var db = await fabrik.CreateDbContextAsync())
            foreach (var id in ids)
            {
                var s = (Datensatz?)await db.FindAsync(typ, id) ?? throw new NichtGefundenException();
                if (f.Angaben.Kosten && !(await Rechte(db, n, (await Ort(db, s)).Projekt)).KostenAendern) throw new KeinZugriffException();
                var k = Klon(s); f.Schreiben(k, wert);
                if (!Equals(f.Lesen(s), f.Lesen(k))) saetze.Add(k);
            }
        if (saetze.Count > 0) await AlleSpeichernAsync(n, saetze);
        return saetze.Count;
    }

    /// <summary>Kopiert einen Raum samt Wänden, Fenstern und Raumteilen. Türen verbinden zwei Räume und werden nicht kopiert.</summary>
    public async Task<int> RaumDuplizierenAsync(Nutzer n, int raumId, string nummer, string bezeichnung)
    {
        var q = await RaumAsync(n, raumId);
        var ziel = (Raum)Klon(q); ziel.Id = 0; ziel.Version = 0; ziel.Nummer = nummer; ziel.Bezeichnung = bezeichnung;
        ziel.RaumeinheitId = null; // sonst stünde ein Geschoss doppelt in der Einheit
        (ziel.IfcId, ziel.Lage, ziel.Kennzeichen) = (null, null, null); // die Kopie steht nicht im Gebäudemodell, Kennzeichen gibt es nur einmal
        var alle = new List<Datensatz> { ziel };
        T Neu<T>(T x) where T : Datensatz
        {
            var k = (T)Klon(x); k.Id = 0; k.Version = 0;
            foreach (var f in Feld.Von(typeof(T)).Where(f => !f.Angaben.Kopierbar && !f.Angaben.Pflicht)) f.Schreiben(k, null);
            alle.Add(k); return k;
        }
        foreach (var w in q.Waende)
        {
            var wand = Neu(w); wand.Raum = ziel;
            foreach (var f in w.Fenster)
            {
                var k = Neu(f); k.Wand = wand; k.AbstandMm = f.AbstandMm; // gleiche Wände, gleiche Lage
                k.Nummer = f.Nummer.StartsWith(q.Nummer + ".", StringComparison.Ordinal) ? nummer + f.Nummer[q.Nummer.Length..] : f.Nummer;
            }
            foreach (var h in w.Heizkoerper) { var k = Neu(h); k.Wand = wand; k.AbstandMm = h.AbstandMm; } // Wartungsintervalle gelten auch für die Kopie, erledigte Wartungen nicht
            foreach (var h in w.Sanitaerobjekte) Neu(h).Wand = wand;
            foreach (var h in w.Medienanschluesse) Neu(h).Wand = wand;
        }
        foreach (var x in q.Leuchten) Neu(x).Raum = ziel;
        foreach (var x in q.Elektroanschluesse) Neu(x).Raum = ziel;
        foreach (var x in q.Datenanschluesse) Neu(x).Raum = ziel;
        foreach (var x in q.Brandmelder) Neu(x).Raum = ziel;
        foreach (var x in q.Entwaesserungen) Neu(x).Raum = ziel;
        foreach (var x in q.Entnahmestellen) Neu(x).Raum = ziel;
        foreach (var x in q.Ausstattungen) Neu(x).Raum = ziel;
        await AlleSpeichernAsync(n, alle);
        return ziel.Id;
    }

    // ---------- Verwaltung ----------

    public async Task<List<(Benutzer Benutzer, List<Projektrolle> Rollen)>> BenutzerAsync(Nutzer n)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        if (!await IstAdmin(db, n)) throw new KeinZugriffException();
        var rollen = (await db.Projektrollen.AsNoTracking().ToListAsync()).ToLookup(r => r.BenutzerId);
        return [.. (await db.Users.AsNoTracking().OrderBy(u => u.UserName).ToListAsync()).Select(u => (u, rollen[u.Id].ToList()))];
    }

    public async Task RolleSetzenAsync(Nutzer n, string benutzerId, int projektId, Rolle? rolle, Fachbereich fach, bool kosten = false)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        if (!await IstAdmin(db, n)) throw new KeinZugriffException();
        var r = await db.Projektrollen.FirstOrDefaultAsync(x => x.BenutzerId == benutzerId && x.ProjektId == projektId);
        if (rolle is null) { if (r is not null) db.Remove(r); }
        else
        {
            if (r is null) db.Add(r = new() { BenutzerId = benutzerId, ProjektId = projektId });
            r.Rolle = rolle.Value; r.Fachbereiche = fach; r.Kosten = kosten;
        }
        await db.SaveChangesAsync();
    }

    public async Task KatalogSpeichernAsync(Nutzer n, Katalogeintrag k)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        if (!await IstAdmin(db, n)) throw new KeinZugriffException();
        var fehler = Pruefung.Pruefen(k);
        if (await db.Katalog.AnyAsync(x => x.Art == k.Art && x.Schluessel == k.Schluessel && x.Id != k.Id)) fehler.Add(new(nameof(k.Schluessel), "Pruef_Doppelt"));
        if (fehler.Count > 0) throw new PruefException(fehler);
        var ziel = k.Id == 0 ? new Katalogeintrag { Art = k.Art, Schluessel = k.Schluessel } : await db.Katalog.FindAsync(k.Id) ?? throw new NichtGefundenException();
        if (k.Id != 0 && ziel.Version != k.Version) throw new KonfliktException(Klon(ziel));
        // Der Schlüssel steht in den Fachdaten und bleibt deshalb unveränderlich
        (ziel.TextDe, ziel.TextEn, ziel.TextEs, ziel.TextFr, ziel.Sortierung, ziel.Aktiv, ziel.Fach, ziel.Gewerk) = (k.TextDe, k.TextEn, k.TextEs, k.TextFr, k.Sortierung, k.Aktiv, k.Fach, k.Gewerk);
        ziel.Version++; ziel.GeaendertUtc = DateTime.UtcNow; ziel.GeaendertVon = n.Name;
        if (k.Id == 0) db.Add(ziel);
        await db.SaveChangesAsync();
    }

    /// <summary>Sucht Heizkörper; jedes Wort muss in Firma, Art, Serie, Typ oder einem Maß vorkommen.</summary>
    public async Task<List<VdiHeizkoerper>> VdiAsync(string? suche, int anzahl = 200)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        var q = db.VdiHeizkoerper.AsNoTracking();
        foreach (var wort in (suche ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(8))
        {
            var muster = "%" + wort.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            var mass = int.TryParse(wort, out var m) ? m : -1;
            q = q.Where(v => EF.Functions.Like(v.Firma, muster, "\\") || EF.Functions.Like(v.Art!, muster, "\\") || EF.Functions.Like(v.Serie!, muster, "\\") || EF.Functions.Like(v.Typ!, muster, "\\")
                || v.BauhoeheMm == mass || v.BaulaengeMm == mass);
        }
        return await q.OrderBy(v => v.Firma).ThenBy(v => v.Serie).ThenBy(v => v.Typ).ThenBy(v => v.BauhoeheMm).ThenBy(v => v.BaulaengeMm).Take(anzahl).ToListAsync();
    }

    /// <summary>Ersetzt den Bestand der Firma in einer Transaktion: Schlägt der Import fehl, bleibt der alte Stand.</summary>
    public async Task VdiErsetzenAsync(Nutzer n, IReadOnlyList<VdiHeizkoerper> neu)
    {
        if (neu.Count == 0) return;
        await using var db = await fabrik.CreateDbContextAsync();
        if (!await IstAdmin(db, n)) throw new KeinZugriffException();
        await using var tx = await db.Database.BeginTransactionAsync();
        var firmen = neu.Select(v => v.Firma).Distinct().ToList();
        await db.VdiHeizkoerper.Where(v => firmen.Contains(v.Firma)).ExecuteDeleteAsync();
        db.AddRange(neu);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    public async Task<List<Berichtsvorlage>> VorlagenAsync(Nutzer n, int projektId)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        await LesenPruefen(db, n, projektId);
        return await db.Berichtsvorlagen.AsNoTracking().Where(v => v.ProjektId == projektId).OrderBy(v => v.Name).ToListAsync();
    }

    public async Task VorlageSpeichernAsync(Nutzer n, Berichtsvorlage v, bool loeschen = false)
    {
        await using var db = await fabrik.CreateDbContextAsync();
        if (!(await Rechte(db, n, v.ProjektId)).Aendern(Fachbereich.Alle)) throw new KeinZugriffException();
        var alt = await db.Berichtsvorlagen.FirstOrDefaultAsync(x => x.ProjektId == v.ProjektId && x.Name == v.Name);
        if (alt is not null) db.Remove(alt);
        if (!loeschen) db.Add(new Berichtsvorlage { ProjektId = v.ProjektId, Name = v.Name, Liste = v.Liste, Spalten = v.Spalten, Filter = v.Filter });
        await db.SaveChangesAsync();
    }

    // ---------- Hilfen ----------

    /// <summary>Speicherbare Spalten: Fachfelder und Verweise, nicht Id, Version und Navigationen.</summary>
    public static IEnumerable<System.Reflection.PropertyInfo> Spalten(Type typ) => typ.GetProperties().Where(p => p.CanWrite && p.DeclaringType != typeof(Datensatz)
        && (p.PropertyType.IsValueType || p.PropertyType == typeof(string)));

    /// <summary>Namen der Spalten, in denen sich zwei Fassungen unterscheiden, eigene Merkmale einzeln als „M_Kennung“.</summary>
    public static List<string> Unterschiede(Datensatz a, Datensatz b) => [.. Spalten(a.GetType()).Where(p => !Equals(p.GetValue(a), p.GetValue(b)))
        .SelectMany(p => p.Name == nameof(IMerkmaltraeger.Zusatzwerte) ? Eigenmerkmale.Unterschiede(((IMerkmaltraeger)a).Zusatzwerte, ((IMerkmaltraeger)b).Zusatzwerte).Select(x => Eigenmerkmale.Vorsatz + x.Kennung) : [p.Name])];

    public static Datensatz Klon(Datensatz s)
    {
        var k = (Datensatz)Activator.CreateInstance(s.GetType())!;
        foreach (var p in Spalten(s.GetType())) p.SetValue(k, p.GetValue(s));
        (k.Id, k.Version, k.GeaendertUtc, k.GeaendertVon) = (s.Id, s.Version, s.GeaendertUtc, s.GeaendertVon);
        return k;
    }

    private static KonfliktException Konflikt(Rechte r, Datensatz stand) { var k = Klon(stand); Verdecken(r, [k]); return new(k); }

    private static void VerweiseUebernehmen(Datensatz s)
    {

        if (s is IRaumteil rt && s.GetType().GetProperty("Raum")?.GetValue(s) is Raum { Id: > 0 } r) rt.RaumId = r.Id;
        if (s is Ausstattung { Raum: { Id: > 0 } ar } a1) a1.RaumId = ar.Id;
        if (s is Ausstattung { Raumeinheit: { Id: > 0 } ae } a2) a2.RaumeinheitId = ae.Id;
        if (s is IWandteil wt && s.GetType().GetProperty("Wand")?.GetValue(s) is Wand { Id: > 0 } w) wt.WandId = w.Id;
        if (s is Tuerseite { Tuer: { Id: > 0 } t } ts) ts.TuerId = t.Id;
        if (s is Wartung { Bauteil: { Id: > 0 } b } wa) _ = b switch { Ausstattung => wa.AusstattungId = b.Id, Heizkoerper => wa.HeizkoerperId = b.Id, Tuer => wa.TuerId = b.Id, _ => wa.BrandmelderId = b.Id };
    }

    private static async Task<(int Projekt, int? Raum)> Ort(RaumbuchKontext db, Datensatz s)
    {
        async Task<int> Geb(int id) => await db.Gebaeude.Where(g => g.Id == id).Select(g => (int?)g.ProjektId).FirstOrDefaultAsync() ?? throw new NichtGefundenException();
        async Task<(int, int?)> Rau(int id) => (await db.Raeume.Where(r => r.Id == id).Select(r => (int?)r.Gebaeude!.ProjektId).FirstOrDefaultAsync() ?? throw new NichtGefundenException(), id);
        async Task<(int, int?)> Wan(int id) => await Rau(await db.Waende.Where(w => w.Id == id).Select(w => (int?)w.RaumId).FirstOrDefaultAsync() ?? throw new NichtGefundenException());
        async Task<(int, int?)> Aus(Ausstattung a) => a.RaumId is { } raum ? await Rau(raum) : (await Geb(await db.Raumeinheiten.Where(e => e.Id == a.RaumeinheitId).Select(e => (int?)e.GebaeudeId).FirstOrDefaultAsync() ?? throw new NichtGefundenException()), null);
        return s switch
        {
            Projekt p => (p.Id, null),
            Gebaeude g => (g.ProjektId, null),
            Raumtyp t => (t.ProjektId, null),
            Bedarf b => (b.ProjektId, null),
            Merkmaldefinition m => (m.ProjektId, null),
            Preisposition p => (p.ProjektId ?? 0, null), // 0 = zentrale Liste, dort hat nur der Administrator Rechte
            Geschoss g => (await Geb(g.GebaeudeId), null),
            Bereich b => (await Geb(b.GebaeudeId), null),
            Raumeinheit e => (await Geb(e.GebaeudeId), null),
            Ausstattung a => await Aus(a),
            Tuer t => (await Geb(t.GebaeudeId), null),
            Raum r => (await Geb(r.GebaeudeId), r.Id == 0 ? null : r.Id),
            IRaumteil t => await Rau(t.RaumId),
            IWandteil w => await Wan(w.WandId),
            Wartung { TuerId: { } id } => (await Geb(await db.Tueren.Where(t => t.Id == id).Select(t => (int?)t.GebaeudeId).FirstOrDefaultAsync() ?? throw new NichtGefundenException()), null),
            Wartung { HeizkoerperId: { } id } => await Wan(await db.Set<Heizkoerper>().Where(h => h.Id == id).Select(h => (int?)h.WandId).FirstOrDefaultAsync() ?? throw new NichtGefundenException()),
            Wartung { BrandmelderId: { } id } => await Rau(await db.Set<Brandmelder>().Where(b => b.Id == id).Select(b => (int?)b.RaumId).FirstOrDefaultAsync() ?? throw new NichtGefundenException()),
            Wartung w => await Aus(await db.Ausstattungen.AsNoTracking().FirstOrDefaultAsync(a => a.Id == w.AusstattungId) ?? throw new NichtGefundenException()),
            _ => throw new InvalidOperationException(s.GetType().Name)
        };
    }

    private static async Task<Rechte> RechtPruefen(RaumbuchKontext db, Nutzer n, Datensatz s, List<string>? felder, IReadOnlyList<Merkmaldefinition>? merkmale = null)
    {
        if (s is Projekt { Id: 0 }) return await IstAdmin(db, n) ? new(true, null, Fachbereich.Alle) : throw new KeinZugriffException();
        var r = await Rechte(db, n, (await Ort(db, s)).Projekt);
        var ok = s is Raum && felder is not null
            ? felder.All(f => r.Aendern(merkmale?.FirstOrDefault(m => Eigenmerkmale.Vorsatz + m.Kennung == f) is { } eigen ? eigen.Fach : Feld.Von<Raum>().FirstOrDefault(x => x.Name == f) is { } x ? Raum.FachDerGruppe(x.Gruppe) : Fachbereich.Architektur))
            : s switch
            {
                IGewerkteil g => await Gewerk(g.Gewerk),
                Anhang { MangelId: { } id } => await Gewerk(await db.Maengel.Where(m => m.Id == id).Select(m => m.Gewerk).FirstOrDefaultAsync() ?? ""),
                Wartung w => r.Aendern(w.Bauteilart),
                _ => r.Aendern(s.GetType())
            };
        async Task<bool> Gewerk(string g) => r.Baustelle(await db.Katalog.Where(k => k.Art == "Gewerk" && k.Schluessel == g).Select(k => k.Fach).FirstOrDefaultAsync() ?? Fachbereich.Keiner);
        return ok ? r : throw new KeinZugriffException();
    }

    /// <summary>Verweise müssen im selben Gebäude bzw. Projekt liegen, Nummern eindeutig sein.</summary>
    private static async Task BezuegePruefen(RaumbuchKontext db, Datensatz s)
    {
        var f = new List<Pruefmeldung>();
        void Doppelt(string feld) => f.Add(new(feld, "Pruef_Doppelt"));
        void Ungueltig(string feld) => f.Add(new(feld, "Pruef_Ungueltig"));
        switch (s)
        {
            case Gebaeude g when await db.Gebaeude.AnyAsync(x => x.ProjektId == g.ProjektId && x.Kurz == g.Kurz && x.Id != g.Id): Doppelt("Kurz"); break;
            case Geschoss g when await db.Geschosse.AnyAsync(x => x.GebaeudeId == g.GebaeudeId && x.Kurz == g.Kurz && x.Id != g.Id): Doppelt("Kurz"); break;
            case Bereich g when await db.Bereiche.AnyAsync(x => x.GebaeudeId == g.GebaeudeId && x.Kurz == g.Kurz && x.Id != g.Id): Doppelt("Kurz"); break;
            case Raumeinheit e:
                if (await db.Raumeinheiten.AnyAsync(x => x.GebaeudeId == e.GebaeudeId && x.Kurz == e.Kurz && x.Id != e.Id)) Doppelt("Kurz");
                if (e.Id > 0 && await db.Raeume.AnyAsync(x => x.RaumeinheitId == e.Id && x.GebaeudeId != e.GebaeudeId)) Ungueltig("GebaeudeId");
                break;
            case Raumtyp t when await db.Raumtypen.AnyAsync(x => x.ProjektId == t.ProjektId && x.Name == t.Name && x.Id != t.Id): Doppelt("Name"); break;
            case Merkmaldefinition m:
                var andere = (await MerkmaleAsync(db, m.ProjektId)).ToLookup(x => x.Id == m.Id); static bool Gleich(string? a, string? b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
                if (andere[false].Any(x => Gleich(x.Kennung, m.Kennung))) Doppelt(nameof(m.Kennung));
                if (andere[false].Any(x => Gleich(x.Name, m.Name))) Doppelt(nameof(m.Name));
                if (andere[false].Any(x => Gleich(x.IfcSatz, m.IfcSatz) && Gleich(x.IfcName ?? x.Kennung, m.IfcName ?? m.Kennung))) Doppelt(nameof(m.IfcName));
                if (andere[true].FirstOrDefault() is { } vorher)
                {
                    if (vorher.Kennung != m.Kennung) Ungueltig(nameof(m.Kennung));
                    // Gespeicherte Werte müssen zur Festlegung passen, sonst ließe sich der Raum nicht mehr speichern
                    if (vorher.Art != m.Art || !vorher.Auswahl.All(m.Auswahl.Contains))
                    {
                        var werte = await Merkmalwerte(db, vorher);
                        if (vorher.Art != m.Art && werte.Count > 0) f.Add(new(nameof(m.Art), "Pruef_MerkmalBelegt", werte.Count));
                        else if (werte.OfType<string>().FirstOrDefault(w => m.Art == Merkmalart.Auswahl && !m.Auswahl.Contains(w)) is { } fehlt) f.Add(new(nameof(m.Auswahlwerte), "Pruef_AuswahlBelegt", fehlt));
                    }
                }
                break;
            case Bedarf bd:
                if (!await db.Raumtypen.AnyAsync(x => x.Id == bd.RaumtypId && x.ProjektId == bd.ProjektId)) Ungueltig("RaumtypId");
                if (bd.GebaeudeId is { } bg && !await db.Gebaeude.AnyAsync(x => x.Id == bg && x.ProjektId == bd.ProjektId)) Ungueltig("GebaeudeId");
                if (await db.Bedarfe.AnyAsync(x => x.ProjektId == bd.ProjektId && x.RaumtypId == bd.RaumtypId && x.GebaeudeId == bd.GebaeudeId && x.Id != bd.Id)) Doppelt("RaumtypId");
                break;
            case Preisposition p when await db.Preise.AnyAsync(x => x.ProjektId == p.ProjektId && x.Bauteilart == p.Bauteilart && x.Schluessel == p.Schluessel && x.Bezeichnung == p.Bezeichnung && x.Id != p.Id): Doppelt("Bezeichnung"); break;
            case IGewerkteil g when !await db.Katalog.AnyAsync(k => k.Art == "Gewerk" && k.Schluessel == g.Gewerk): Ungueltig("Gewerk"); break;
            case Anhang { MangelId: { } mid } an when !await db.Maengel.AnyAsync(x => x.Id == mid && x.RaumId == an.RaumId): Ungueltig("Dateiname"); break;
            case Tuer t when await db.Tueren.AnyAsync(x => x.GebaeudeId == t.GebaeudeId && x.Nummer == t.Nummer && x.Id != t.Id): Doppelt("Nummer"); break;
            case Wand w when await db.Waende.AnyAsync(x => x.RaumId == w.RaumId && x.Nummer == w.Nummer && x.Id != w.Id): Doppelt("Nummer"); break;
            case Fenster x:
                var geb = await db.Waende.Where(w => w.Id == x.WandId).Select(w => w.Raum!.GebaeudeId).FirstAsync();
                if (await db.Fenster.AnyAsync(y => y.Wand!.Raum!.GebaeudeId == geb && y.Nummer == x.Nummer && y.Id != x.Id)) Doppelt("Nummer");
                break;
            case Raum r:
                if (await db.Raeume.AnyAsync(x => x.GebaeudeId == r.GebaeudeId && x.Nummer == r.Nummer && x.Id != r.Id)) Doppelt("Nummer");
                if (!await db.Geschosse.AnyAsync(g => g.Id == r.GeschossId && g.GebaeudeId == r.GebaeudeId)) Ungueltig("GeschossId");
                if (r.BereichId is { } b && !await db.Bereiche.AnyAsync(x => x.Id == b && x.GebaeudeId == r.GebaeudeId)) Ungueltig("BereichId");
                if (r.RaumeinheitId is { } re && !await db.Raumeinheiten.AnyAsync(x => x.Id == re && x.GebaeudeId == r.GebaeudeId)) Ungueltig("RaumeinheitId");
                if (r.RaumtypId is { } rt && !await db.Raumtypen.AnyAsync(x => x.Id == rt && x.Projekt!.Gebaeude.Any(g => g.Id == r.GebaeudeId))) Ungueltig("RaumtypId");
                break;
            case Tuerseite t:
                if (!await db.Tueren.AnyAsync(x => x.Id == t.TuerId && x.GebaeudeId == db.Waende.Where(w => w.Id == t.WandId).Select(w => w.Raum!.GebaeudeId).First())) Ungueltig("TuerId");
                if (await db.Tuerseiten.AnyAsync(x => x.TuerId == t.TuerId && x.WandId == t.WandId && x.Id != t.Id)) Doppelt("WandId");
                if (await db.Tuerseiten.CountAsync(x => x.TuerId == t.TuerId && x.Id != t.Id) >= 2) f.Add(new("TuerId", "Pruef_ZweiSeiten"));
                break;
        }
        if (s is IGekennzeichnet { Kennzeichen: { } kz } && await MitKennzeichen(db, (await Ort(db, s)).Projekt, kz, s) is { } anderer)
            f.Add(new(nameof(IGekennzeichnet.Kennzeichen), "Pruef_KennzeichenDoppelt", $"{Texte.Art(anderer.GetType())} {Titel(anderer)}".Trim()));
        if (f.Count > 0) throw new PruefException(f) { Satz = s };
    }

    /// <summary>Anderer Satz des Projekts mit diesem Referenzkennzeichen, gleich welcher Art.</summary>
    private static async Task<Datensatz?> MitKennzeichen(RaumbuchKontext db, int p, string kennzeichen, Datensatz s)
    {
        async Task<Datensatz?> In<T>(Expression<Func<T, bool>> imProjekt) where T : Datensatz
        {
            var selbst = s is T ? s.Id : 0;
            return await db.Set<T>().AsNoTracking().Where(x => EF.Property<string?>(x, nameof(IGekennzeichnet.Kennzeichen)) == kennzeichen && x.Id != selbst).Where(imProjekt).FirstOrDefaultAsync();
        }
        return await In<Raum>(x => x.Gebaeude!.ProjektId == p) ?? await In<Gebaeude>(x => x.ProjektId == p) ?? await In<Geschoss>(x => x.Gebaeude!.ProjektId == p) ?? await In<Bereich>(x => x.Gebaeude!.ProjektId == p) ?? await In<Raumeinheit>(x => x.Gebaeude!.ProjektId == p)
            ?? await In<Tuer>(x => x.Gebaeude!.ProjektId == p) ?? await In<Wand>(x => x.Raum!.Gebaeude!.ProjektId == p) ?? await In<Fenster>(x => x.Wand!.Raum!.Gebaeude!.ProjektId == p)
            ?? await In<Heizkoerper>(x => x.Wand!.Raum!.Gebaeude!.ProjektId == p) ?? await In<Sanitaerobjekt>(x => x.Wand!.Raum!.Gebaeude!.ProjektId == p) ?? await In<Medienanschluss>(x => x.Wand!.Raum!.Gebaeude!.ProjektId == p)
            ?? await In<Leuchte>(x => x.Raum!.Gebaeude!.ProjektId == p) ?? await In<Elektroanschluss>(x => x.Raum!.Gebaeude!.ProjektId == p) ?? await In<Datenanschluss>(x => x.Raum!.Gebaeude!.ProjektId == p)
            ?? await In<Brandmelder>(x => x.Raum!.Gebaeude!.ProjektId == p) ?? await In<Entwaesserung>(x => x.Raum!.Gebaeude!.ProjektId == p) ?? await In<Entnahmestelle>(x => x.Raum!.Gebaeude!.ProjektId == p)
            ?? await In<Ausstattung>(x => x.Raum!.Gebaeude!.ProjektId == p || x.Raumeinheit!.Gebaeude!.ProjektId == p);
    }

    /// <summary>Lädt den Verweis nach, aus dem der Titel im Verlauf entsteht.</summary>
    private static Task FuerTitel(RaumbuchKontext db, Datensatz s) => s is Bedarf b ? db.Entry(b).Reference(x => x.Raumtyp).LoadAsync() : Task.CompletedTask;

    public static string Titel(Datensatz s) => s switch
    {
        Raum r => $"{r.Nummer} {r.Bezeichnung}",
        Projekt p => p.Name,
        Merkmaldefinition m => m.Name,
        Raumtyp t => t.Name,
        Bedarf b => $"{b.Anzahl} × {b.Raumtyp?.Name}".TrimEnd(' ', '×'),
        Ausstattung a => a.Bezeichnung,
        Preisposition p => p.Bezeichnung,
        Anhang a => a.Dateiname,
        Raumstand r => r.Gewerk,
        Mangel m => $"{m.Nummer} {(m.Beschreibung.Length > 60 ? m.Beschreibung[..60] + "…" : m.Beschreibung).ReplaceLineEndings(" ")}",
        Pruefergebnis p => p.TextDe,
        Wartung w => w.Beschreibung,
        _ => (s.GetType().GetProperty("Nummer") ?? s.GetType().GetProperty("Kurz") ?? s.GetType().GetProperty("Art") ?? s.GetType().GetProperty("Modell"))?.GetValue(s) as string ?? ""
    };

    private static string? AlsText(object? w) => w switch
    {
        null => null,
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => w.ToString()
    };
}
