using HubeSoft.Raumbuch.Daten;
using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace HubeSoft.Raumbuch.Tests;

/// <summary>Echte SQLite-Datei je Test, damit Sperren, Indizes und Transaktionen wie im Betrieb wirken.</summary>
public sealed class DienstTests : IAsyncLifetime
{
    private readonly string _ordner = Path.Combine(Path.GetTempPath(), "hsrb-" + Guid.NewGuid().ToString("N"));
    private string Datei => Path.Combine(_ordner, "t.db");
    private sealed class Fabrik(string datei) : IDbContextFactory<RaumbuchKontext>
    {
        public RaumbuchKontext CreateDbContext() => new(new DbContextOptionsBuilder<RaumbuchKontext>().UseSqlite(RaumbuchKontext.Verbindung(datei)).Options);
    }
    private Fabrik _fabrik = null!;
    private Raumbuchdienst _dienst = null!;
    private readonly Nutzer _admin = new("a", "Admin"), _hls = new("h", "Planer HLS"), _leser = new("l", "Leser"), _fremd = new("f", "Fremd");
    private int _projekt;

    /// <summary>Ausgangsbestand wird einmal über den echten Dienst angelegt; jeder Test arbeitet auf seiner eigenen Kopie.</summary>
    private static readonly Lazy<Task<(byte[] Datei, int Projekt)>> Vorlage = new(VorlageAnlegen);

    private static async Task<(byte[], int)> VorlageAnlegen()
    {
        var ordner = Directory.CreateTempSubdirectory("hsrb-vorlage-").FullName;
        var datei = Path.Combine(ordner, "t.db");
        var (fabrik, admin) = (new Fabrik(datei), new Nutzer("a", "Admin"));
        var dienst = new Raumbuchdienst(fabrik, new());
        await using (var db = fabrik.CreateDbContext())
        {
            await Datenbankpflege.VorbereitenAsync(db, datei, ordner);
            foreach (var (id, name) in new[] { ("a", "Admin"), ("h", "Planer HLS"), ("l", "Leser"), ("f", "Fremd") }) db.Users.Add(new() { Id = id, UserName = id, Anzeigename = name, IstAdmin = id == "a" });
            await db.SaveChangesAsync();
        }
        var projekt = await Demodaten.AnlegenAsync(dienst, admin);
        await dienst.RolleSetzenAsync(admin, "h", projekt, Rolle.Planung, Fachbereich.HLS);
        await dienst.RolleSetzenAsync(admin, "l", projekt, Rolle.Lesen, Fachbereich.Alle);
        var kopie = await Datenbankpflege.SichernAsync(datei, ordner);
        SqliteConnection.ClearAllPools();
        var inhalt = await File.ReadAllBytesAsync(kopie);
        Directory.Delete(ordner, true);
        return (inhalt, projekt);
    }

    public async Task InitializeAsync()
    {
        Directory.CreateDirectory(_ordner);
        (var inhalt, _projekt) = await Vorlage.Value;
        await File.WriteAllBytesAsync(Datei, inhalt);
        _fabrik = new(Datei); _dienst = new(_fabrik, new());
    }

    public Task DisposeAsync() { SqliteConnection.ClearAllPools(); Directory.Delete(_ordner, true); return Task.CompletedTask; }

    private async Task<Raum> Raum(string nr) => (await _dienst.RaeumeAsync(_admin, _projekt)).Single(r => r.Nummer == nr);

    [Fact]
    public async Task Demoprojekt_IstVollstaendigUndOhneUnbekannteAuswahlwerte()
    {
        var raeume = await _dienst.RaeumeAsync(_admin, _projekt);
        Assert.Equal(15, raeume.Count);
        var katalog = (await _dienst.KatalogAsync()).Select(k => (k.Art, k.Schluessel)).ToHashSet();
        var saetze = raeume.Cast<Datensatz>().Concat(raeume.SelectMany(r => r.Waende)).Concat(raeume.SelectMany(r => r.Leuchten)).Concat(raeume.SelectMany(r => r.Elektroanschluesse))
            .Concat(raeume.SelectMany(r => r.Datenanschluesse)).Concat(raeume.SelectMany(r => r.Entnahmestellen)).Concat(raeume.SelectMany(r => r.Waende).SelectMany(w => w.Sanitaerobjekte))
            .Concat(raeume.SelectMany(r => r.Waende).SelectMany(w => w.Medienanschluesse)).Concat(await _dienst.TuerenAsync(_admin, _projekt));
        foreach (var s in saetze) foreach (var f in Feld.Von(s.GetType()).Where(f => f.Angaben.Katalog is not null))
            if (f.Lesen(s) is string w) Assert.Contains((f.Angaben.Katalog!, w), katalog);
    }

    [Fact]
    public async Task GleichzeitigeAenderung_WirdErkanntUndNichtUeberschrieben()
    {
        var a = await Raum("0.1.2"); var b = await Raum("0.1.2");
        a.Bemerkung = "von A"; await _dienst.SpeichernAsync(_admin, a);
        b.TempWinter = 19;
        var k = await Assert.ThrowsAsync<KonfliktException>(() => _dienst.SpeichernAsync(_hls, b));
        Assert.Equal("von A", ((Raum)k.Aktuell).Bemerkung);
        b.Version = k.Aktuell.Version; b.Bemerkung = "von A";
        await _dienst.SpeichernAsync(_hls, b);
        var r = await Raum("0.1.2");
        Assert.Equal(("von A", 19m), (r.Bemerkung, r.TempWinter));
    }

    [Fact]
    public async Task Rechte_GeltenImDienst()
    {
        var r = await Raum("0.1.3");
        r.TempWinter = 22; await _dienst.SpeichernAsync(_hls, r);                      // eigener Fachbereich
        r.Bodenfarbe = "rot"; await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.SpeichernAsync(_hls, r));
        var s = await Raum("0.1.3"); s.TempWinter = 1;
        await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.SpeichernAsync(_leser, s));
        await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.LoeschenAsync(_leser, typeof(Raum), s.Id, s.Version));
        await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.RaumAsync(_fremd, s.Id));
        await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.SpeichernAsync(_hls, new Leuchte { RaumId = s.Id, Art = "Downlight" }));
        await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.SpeichernAsync(_hls, new Projekt { Name = "x" }));
        await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.RolleSetzenAsync(_hls, "h", _projekt, Rolle.Verwaltung, Fachbereich.Alle));
        Assert.Empty(await _dienst.ProjekteAsync(_fremd));
    }

    [Fact]
    public async Task Kostenrecht_VerdecktUndSchuetztKostenangaben()
    {
        await _dienst.RolleSetzenAsync(_admin, "h", _projekt, Rolle.Planung, Fachbereich.Alle);
        async Task<Wartung> W(Nutzer n) => (await _dienst.RaeumeAsync(n, _projekt)).SelectMany(r => r.Ausstattungen).SelectMany(a => a.Wartungen).Single();
        Assert.Equal(180, (await W(_admin)).Kosten);
        var w = await W(_hls);
        Assert.Null(w.Kosten); Assert.Null((await W(_leser)).Kosten);
        w.Firma = "Neu"; await _dienst.SpeichernAsync(_hls, w);                    // verdeckter Wert bleibt erhalten
        Assert.Null(w.Kosten);
        var a = await W(_admin); Assert.Equal(("Neu", 180m), (a.Firma, a.Kosten));
        w.Kosten = 5; await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.SpeichernAsync(_hls, w));
        w.Kosten = null;
        await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.SammelaendernAsync(_hls, typeof(Wartung), [w.Id], "Kosten", 180m));
        a.Kosten = 200; await _dienst.SpeichernAsync(_admin, a);
        var k = await Assert.ThrowsAsync<KonfliktException>(() => _dienst.SpeichernAsync(_hls, w));
        Assert.Null(((Wartung)k.Aktuell).Kosten);
        Assert.DoesNotContain(await _dienst.ProtokollAsync(_hls, _projekt, null), p => p.Feld == "Kosten");
        Assert.Contains(await _dienst.ProtokollAsync(_admin, _projekt, null), p => p.Feld == "Kosten");
        await _dienst.RolleSetzenAsync(_admin, "h", _projekt, Rolle.Planung, Fachbereich.Alle, kosten: true);
        w = await W(_hls); Assert.Equal(200, w.Kosten);
        w.Kosten = 210; await _dienst.SpeichernAsync(_hls, w);
    }

    [Fact]
    public async Task Preise_NurMitKostenrecht_ZentraleListeNurVerwaltungDesProgramms()
    {
        Preisposition P(int? projekt) => new() { ProjektId = projekt, Bauteilart = Preisart.Leuchte, Schluessel = "Downlight", Bezeichnung = "Test", Kostengruppe = "445", Einheit = Einheit.Stueck, Einheitspreis = 12.5m };
        await _dienst.RolleSetzenAsync(_admin, "h", _projekt, Rolle.Planung, Fachbereich.Alle);
        var p = await _dienst.ProjektAsync(_hls, _projekt);
        Assert.Empty(p.Preise); Assert.Null(p.Unvorhergesehenes); Assert.Null(p.Mehrwertsteuer); Assert.All(p.Raumtypen, t => Assert.Null(t.Kostenkennwert));
        await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.SpeichernAsync(_hls, P(_projekt)));
        await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.ZentralpreiseAsync(_hls, _projekt));
        var vorhanden = (await _dienst.ProjektAsync(_admin, _projekt)).Preise[0];
        await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.LoeschenAsync(_hls, typeof(Preisposition), vorhanden.Id, vorhanden.Version));
        Assert.DoesNotContain(await _dienst.ProtokollAsync(_hls, _projekt, null), x => x.Art == nameof(Preisposition));

        await _dienst.RolleSetzenAsync(_admin, "h", _projekt, Rolle.Planung, Fachbereich.HLS, kosten: true);
        await _dienst.SpeichernAsync(_hls, P(_projekt));
        Assert.Contains((await _dienst.ProjektAsync(_hls, _projekt)).Preise, x => x.Bezeichnung == "Test");
        Assert.NotEmpty(await _dienst.ZentralpreiseAsync(_hls, _projekt));                               // lesen zum Übernehmen
        await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.SpeichernAsync(_hls, P(null)));     // ändern nicht
        var zentral = (await _dienst.ZentralpreiseAsync(_admin))[0];
        await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.LoeschenAsync(_hls, typeof(Preisposition), zentral.Id, zentral.Version));
        await _dienst.SpeichernAsync(_admin, P(null));

        await _dienst.RolleSetzenAsync(_admin, "l", _projekt, Rolle.Lesen, Fachbereich.Alle, kosten: true);
        Assert.NotEmpty((await _dienst.ProjektAsync(_leser, _projekt)).Preise);
        await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.SpeichernAsync(_leser, P(_projekt)));
    }

    [Fact]
    public async Task Bedarf_IstEindeutigUndErzeugtRaeumeGanzOderGarNicht()
    {
        var p = await _dienst.ProjektAsync(_admin, _projekt); var t = p.Raumtypen.Single(x => x.Name == "Büro Standard"); var g = p.Gebaeude[0]; var eg = g.Geschosse.Single(x => x.Kurz == "EG");
        var z = Bedarfsrechnung.Von(p).Single(x => x.Typ?.Id == t.Id);
        Assert.Equal((12, 9, 3, 180m), (z.SollAnzahl, z.IstAnzahl, z.Fehlend, z.SollFlaeche!.Value));
        Assert.Equal("Pruef_Doppelt", (await Assert.ThrowsAsync<PruefException>(() => _dienst.SpeichernAsync(_admin, new Bedarf { ProjektId = _projekt, RaumtypId = t.Id }))).Meldungen[0].Schluessel);

        var alt = g.Raeume.Select(r => r.Nummer).ToList();
        var neu = Bedarfsrechnung.Erzeugen(t, z.JeRaum, g.Id, eg.Id, null, "0.1", 3, alt);
        Assert.Equal(["0.1.12", "0.1.13", "0.1.14"], neu.Select(r => r.Nummer)); // vorhanden bis 0.1.11
        await _dienst.SpeichernAsync(_admin, new Raum { GebaeudeId = g.Id, GeschossId = eg.Id, Nummer = "0.1.13", Bezeichnung = "schneller" });
        await Assert.ThrowsAsync<PruefException>(() => _dienst.AlleSpeichernAsync(_admin, neu));
        Assert.DoesNotContain((await _dienst.ProjektAsync(_admin, _projekt)).Gebaeude[0].Raeume, r => r.Nummer == "0.1.12");
        await _dienst.AlleSpeichernAsync(_admin, Bedarfsrechnung.Erzeugen(t, z.JeRaum, g.Id, eg.Id, null, "0.1", 3, [.. alt, "0.1.13"]));
        Assert.Equal(0, Bedarfsrechnung.Von(await _dienst.ProjektAsync(_admin, _projekt)).Single(x => x.Typ?.Id == t.Id).Fehlend);
        var r14 = await Raum("0.1.14"); Assert.Equal((15m, 2500, 20m, Flaechenart.NUF2, true), (r14.Flaeche, r14.HoeheMm, r14.TempWinter, r14.Flaechenart, r14.Barrierefrei));

        Assert.Equal(1, (await _dienst.LoeschvorschauAsync(_admin, typeof(Raumtyp), t.Id))["Bedarf"]);
        await _dienst.LoeschenAsync(_admin, typeof(Raumtyp), t.Id, t.Version);
        Assert.Single((await _dienst.ProjektAsync(_admin, _projekt)).Bedarfe);
    }

    [Fact]
    public async Task Fristen_SammelnUndGemeinsamErledigen()
    {
        async Task<List<Frist>> F() => Fristen.Von(await _dienst.FristbauteileAsync(_admin, _projekt), DateOnly.FromDateTime(DateTime.Today), new([]));
        var alle = await F();
        Assert.Equal(2, alle.Count(f => f.Satz is Tuer));                                  // Türen verbinden zwei Räume und stehen einmal da
        Assert.Contains(alle, f => f.Satz is Brandmelder && f.Stufe == Friststufe.Unbekannt);
        var tuer = alle.First(f => f.Satz is Tuer).Satz; var dusche = alle.First(f => f.Satz is Entnahmestelle).Satz;
        var heute = DateOnly.FromDateTime(DateTime.Today);
        await Assert.ThrowsAsync<PruefException>(() => _dienst.FristenErledigtAsync(_admin, [tuer], new() { Datum = heute.AddDays(1), Beschreibung = "x" }));
        await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.FristenErledigtAsync(_hls, [dusche, tuer], new() { Datum = heute, Beschreibung = "x" })); // Tür gehört zur Architektur
        Assert.Equal(((Entnahmestelle)dusche).LetzteSpuelung, ((Entnahmestelle)(await F()).Single(f => f.Satz is Entnahmestelle && f.Satz.Id == dusche.Id).Satz).LetzteSpuelung);
        await _dienst.FristenErledigtAsync(_admin, [dusche, tuer], new() { Datum = heute, Beschreibung = "Jahresprüfung", Firma = "Muster" });
        var danach = await F();
        Assert.Equal((heute, "Muster", heute.AddDays(365)), danach.Where(f => f.Satz is Tuer && f.Satz.Id == tuer.Id).Select(f => (f.Letzte!.Value, f.Firma!, f.Faellig!.Value)).Single());
        Assert.Equal(heute, danach.Single(f => f.Satz is Entnahmestelle && f.Satz.Id == dusche.Id).Letzte);
        Assert.Equal(1, (await _dienst.LoeschvorschauAsync(_admin, typeof(Tuer), tuer.Id))["Wartung"]);
        var t = (await _dienst.TuerenAsync(_admin, _projekt)).Single(x => x.Id == tuer.Id);
        await _dienst.LoeschenAsync(_admin, typeof(Tuer), t.Id, t.Version);
        await using var db = _fabrik.CreateDbContext(); Assert.Equal(1, await db.Set<Wartung>().CountAsync());
    }

    [Fact]
    public async Task Bauleitung_DarfPlanungsdatenNichtAendern()
    {
        await _dienst.RolleSetzenAsync(_admin, "f", _projekt, Rolle.Bauleitung, Fachbereich.Alle);
        var r = await Raum("0.1.3"); r.TempWinter = 22;
        await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.SpeichernAsync(_fremd, r));
        await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.SpeichernAsync(_fremd, new Leuchte { RaumId = r.Id, Art = "Downlight" }));
    }

    [Fact]
    public async Task GesperrterNutzer_VerliertSofortDenZugriff()
    {
        await using (var db = _fabrik.CreateDbContext()) await db.Users.Where(u => u.Id == "h").ExecuteUpdateAsync(s => s.SetProperty(u => u.Aktiv, false));
        await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.ProjektAsync(_hls, _projekt));
    }

    [Fact]
    public async Task VerschiebenInFremdesProjekt_IstNichtMoeglich()
    {
        var p2 = new Projekt { Name = "Zweites" }; await _dienst.SpeichernAsync(_admin, p2);
        var g2 = new Gebaeude { ProjektId = p2.Id, Kurz = "B", Name = "B" }; await _dienst.SpeichernAsync(_admin, g2);
        var e2 = new Geschoss { GebaeudeId = g2.Id, Kurz = "EG", Name = "EG" }; await _dienst.SpeichernAsync(_admin, e2);
        var r2 = new Raum { GebaeudeId = g2.Id, GeschossId = e2.Id, Nummer = "1", Bezeichnung = "R" }; await _dienst.SpeichernAsync(_admin, r2);
        await _dienst.RolleSetzenAsync(_admin, "h", _projekt, Rolle.Planung, Fachbereich.Alle);
        var l = (await Raum("0.1.2")).Leuchten[0]; l.Raum = null; l.RaumId = r2.Id;
        await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.SpeichernAsync(_hls, l));
        var r = await Raum("0.1.2"); r.GeschossId = e2.Id;
        await Assert.ThrowsAsync<PruefException>(() => _dienst.SpeichernAsync(_admin, r));
    }

    [Fact]
    public async Task Eindeutigkeit_UndHoechstensZweiTuerseiten()
    {
        var r = await Raum("0.1.2"); r.Nummer = "0.1.3";
        Assert.Equal("Pruef_Doppelt", (await Assert.ThrowsAsync<PruefException>(() => _dienst.SpeichernAsync(_admin, r))).Meldungen[0].Schluessel);
        var t = (await _dienst.TuerenAsync(_admin, _projekt)).First(x => x.Seiten.Count == 2);
        var w = (await Raum("U.1.1")).Waende[0];
        Assert.Contains((await Assert.ThrowsAsync<PruefException>(() => _dienst.SpeichernAsync(_admin, new Tuerseite { TuerId = t.Id, WandId = w.Id }))).Meldungen, m => m.Schluessel == "Pruef_ZweiSeiten");
    }

    [Fact]
    public async Task Sammelvorgang_GanzOderGarNicht()
    {
        var r = await Raum("0.1.2");
        var neu = new Wand { RaumId = r.Id, Nummer = "X" };
        await Assert.ThrowsAsync<PruefException>(() => _dienst.AlleSpeichernAsync(_admin, [neu, new Wand { RaumId = r.Id, Nummer = "X" }]));
        Assert.Equal(0, neu.Id);
        Assert.Equal(4, (await Raum("0.1.2")).Waende.Count);
        var ids = (await _dienst.RaeumeAsync(_admin, _projekt)).Select(x => x.Id).ToList();
        Assert.True(await _dienst.SammelaendernAsync(_admin, typeof(Raum), ids, "Reinigungsart", "Hochdruck") > 10);
        Assert.All(await _dienst.RaeumeAsync(_admin, _projekt), x => Assert.Equal("Hochdruck", x.Reinigungsart));
        await Assert.ThrowsAsync<PruefException>(() => _dienst.SammelaendernAsync(_admin, typeof(Raum), ids, "Nummer", "1"));
    }

    [Fact]
    public async Task Loeschen_VorschauStimmtMitErgebnisUeberein()
    {
        var r = await Raum("0.1.2");
        var v = await _dienst.LoeschvorschauAsync(_admin, typeof(Raum), r.Id);
        Assert.Equal((4, 2, 1, 1), (v["Wand"], v["Fenster"], v["Tuerseite"], v["Leuchte"]));
        await _dienst.LoeschenAsync(_admin, typeof(Raum), r.Id, r.Version);
        await using var db = _fabrik.CreateDbContext();
        Assert.False(await db.Waende.AnyAsync(w => w.RaumId == r.Id));
        Assert.Equal(12, await db.Tueren.CountAsync());                                   // Türen bleiben, nur die Seite entfällt
        Assert.True(await db.Protokoll.AnyAsync(p => p.RaumId == r.Id && p.Aktion == Aktion.Geloescht));
        var g = await db.Geschosse.FirstAsync(x => x.Kurz == "EG");
        Assert.Equal("Pruef_NochRaeume", (await Assert.ThrowsAsync<PruefException>(() => _dienst.LoeschenAsync(_admin, typeof(Geschoss), g.Id, g.Version))).Meldungen[0].Schluessel);
        var p = await db.Projekte.SingleAsync();
        await _dienst.LoeschenAsync(_admin, typeof(Projekt), p.Id, p.Version);
        Assert.Equal(0, await db.Raeume.CountAsync() + await db.Tueren.CountAsync() + await db.Waende.CountAsync() + await db.Gebaeude.CountAsync());
    }

    [Fact]
    public async Task Duplizieren_KopiertTeileAberKeineTueren()
    {
        var q = await Raum("1.1.2");
        var id = await _dienst.RaumDuplizierenAsync(_admin, q.Id, "1.1.3", "Labor 2");
        var k = await _dienst.RaumAsync(_admin, id);
        Assert.Equal((4, "1.1.3.1", 0, 5), (k.Waende.Count, k.Waende[0].Fenster[0].Nummer, k.Waende.Sum(w => w.Tuerseiten.Count), k.Waende.Sum(w => w.Medienanschluesse.Count)));
        Assert.Null(k.Ausstattungen[0].Inventarnummer);
        Assert.Empty(k.Ausstattungen[0].Wartungen);
    }

    [Fact]
    public async Task Protokoll_NenntFeldAltNeu()
    {
        var r = await Raum("0.1.2"); r.HoeheMm = 3000; await _dienst.SpeichernAsync(_admin, r);
        var e = (await _dienst.ProtokollAsync(_leser, _projekt, r.Id))[0];
        Assert.Equal(("HoeheMm", "2800", "3000", "Admin"), (e.Feld, e.Alt, e.Neu, e.Benutzer));
    }

    [Fact]
    public async Task Sicherung_LaesstSichZurueckspielen()
    {
        var s = await Datenbankpflege.SichernAsync(Datei, _ordner);
        var r = await Raum("0.1.2"); await _dienst.LoeschenAsync(_admin, typeof(Raum), r.Id, r.Version);
        SqliteConnection.ClearAllPools();
        await Datenbankpflege.ZurueckspielenAsync(s, Datei, _ordner);
        Assert.Equal(r.Bezeichnung, (await Raum("0.1.2")).Bezeichnung);
    }

    [Fact]
    public async Task VieleGleichzeitigeSchreiber_KeinVerlust()
    {
        var raeume = await _dienst.RaeumeAsync(_admin, _projekt);
        await Task.WhenAll(Enumerable.Range(0, 25).Select(i => Task.Run(async () =>
        {
            for (var k = 0; k < 4; k++)
                await _dienst.SpeichernAsync(_admin, new Leuchte { RaumId = raeume[i % raeume.Count].Id, Art = "Strahler", Bemerkung = $"{i}/{k}" });
        })));
        await using var db = _fabrik.CreateDbContext();
        Assert.Equal(100, await db.Set<Leuchte>().CountAsync(l => l.Art == "Strahler"));
    }
}
