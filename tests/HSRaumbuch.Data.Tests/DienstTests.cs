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
        Assert.Equal(18, raeume.Count);
        var katalog = (await _dienst.KatalogAsync()).Select(k => (k.Art, k.Schluessel)).ToHashSet();
        var saetze = raeume.Cast<Datensatz>().Concat(raeume.SelectMany(r => r.Waende)).Concat(raeume.SelectMany(r => r.Leuchten)).Concat(raeume.SelectMany(r => r.Elektroanschluesse))
            .Concat(raeume.SelectMany(r => r.Datenanschluesse)).Concat(raeume.SelectMany(r => r.Entnahmestellen)).Concat(raeume.SelectMany(r => r.Waende).SelectMany(w => w.Sanitaerobjekte))
            .Concat((await _dienst.ProjektAsync(_admin, _projekt)).Gebaeude.SelectMany(g => g.Raumeinheiten))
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
    public async Task Abnahme_RegelnGeltenImDienst()
    {
        await _dienst.RolleSetzenAsync(_admin, "f", _projekt, Rolle.Bauleitung, Fachbereich.Keiner);
        async Task<Raumstand> St(string g, string nr = "0.1.3") => (await Raum(nr)).Staende.Single(s => s.Gewerk == g);
        async Task Setzen(Nutzer n, string g, Baustand b, string? grund = null) { var s = await St(g); s.Stand = b; s.Ruecknahmegrund = grund; await _dienst.SpeichernAsync(n, s); }
        async Task<string> Fehler(Func<Task> t) => (await Assert.ThrowsAsync<PruefException>(t)).Meldungen.Single().Schluessel;
        var r = await Raum("0.1.3");

        // Planung HLS: nur eigene Gewerke, nie abnehmen
        await Setzen(_hls, "Heizung", Baustand.Ausgefuehrt);
        var h = await St("Heizung"); Assert.Equal(("Planer HLS", DateOnly.FromDateTime(DateTime.Today)), (h.AusgefuehrtVon, h.AusgefuehrtAm!.Value));
        await Assert.ThrowsAsync<KeinZugriffException>(() => Setzen(_hls, "Maler", Baustand.Ausgefuehrt));
        await Assert.ThrowsAsync<KeinZugriffException>(() => Setzen(_hls, "Heizung", Baustand.Abgenommen));
        await Assert.ThrowsAsync<KeinZugriffException>(() => Setzen(_leser, "Heizung", Baustand.Geplant));
        await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.SpeichernAsync(_hls, new Mangel { RaumId = r.Id, Gewerk = "Maler", Beschreibung = "x" }));

        // Sperren: erst Prüfpunkte, dann wesentliche Mängel
        Assert.Equal("Pruef_OffenePunkte", await Fehler(() => Setzen(_fremd, "Heizung", Baustand.Abgenommen)));
        var punkte = (await _dienst.KatalogAsync()).Where(k => k.Art == "Pruefpunkt" && k.Gewerk == "Heizung").ToList();
        var ergebnisse = punkte.Select(p => new Pruefergebnis { RaumId = r.Id, Gewerk = "Heizung", Pruefpunkt = p.Schluessel, TextDe = "gefälscht" }).ToList();
        await _dienst.AlleSpeichernAsync(_fremd, [.. ergebnisse]);
        Assert.All((await Raum("0.1.3")).Pruefergebnisse.Where(p => p.Gewerk == "Heizung"), p => Assert.Contains(punkte, k => k.TextDe == p.TextDe && k.TextFr == p.TextFr));
        await Assert.ThrowsAsync<KonfliktException>(() => _dienst.SpeichernAsync(_hls, new Pruefergebnis { RaumId = r.Id, Gewerk = "Heizung", Pruefpunkt = punkte[0].Schluessel })); // zweiter Bauleiter
        await _dienst.SpeichernAsync(_hls, new Mangel { RaumId = r.Id, Gewerk = "Heizung", Beschreibung = "undicht", Wesentlich = true });
        Assert.Equal("Pruef_OffeneMaengel", await Fehler(() => Setzen(_fremd, "Heizung", Baustand.Abgenommen)));
        async Task<Mangel> M() => (await Raum("0.1.3")).Maengel.Single(x => x.Beschreibung == "undicht");
        var m = await M(); m.Wesentlich = false; await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.SpeichernAsync(_hls, m)); // Sperre nicht umgehbar
        m = await M(); m.Status = Mangelstatus.Geprueft; await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.SpeichernAsync(_hls, m));
        m = await M(); await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.LoeschenAsync(_hls, typeof(Mangel), m.Id, m.Version));
        m.Status = Mangelstatus.Behoben; await _dienst.SpeichernAsync(_hls, m);
        Assert.Equal("Pruef_OffeneMaengel", await Fehler(() => Setzen(_fremd, "Heizung", Baustand.Abgenommen))); // behoben gemeldet genügt nicht
        m = await M(); m.Status = Mangelstatus.Geprueft; await _dienst.SpeichernAsync(_fremd, m);
        await Setzen(_fremd, "Heizung", Baustand.Abgenommen);

        // Danach gesperrt, auch für die Verwaltung und gegen Löschen
        h = await St("Heizung"); Assert.Equal(("Fremd", "Planer HLS"), (h.AbgenommenVon, h.AusgefuehrtVon));
        var e = (await Raum("0.1.3")).Pruefergebnisse.First(p => p.Gewerk == "Heizung"); e.Ergebnis = Ergebnis.Entfaellt;
        Assert.Equal("Pruef_Abgenommen", await Fehler(() => _dienst.SpeichernAsync(_admin, e)));
        Assert.Equal("Pruef_Abgenommen", await Fehler(() => _dienst.LoeschenAsync(_admin, typeof(Pruefergebnis), e.Id, e.Version)));
        Assert.Equal("Pruef_Abgenommen", await Fehler(() => _dienst.LoeschenAsync(_admin, typeof(Raumstand), h.Id, h.Version)));
        r = await Raum("0.1.3"); Assert.Equal("Pruef_Abgenommen", await Fehler(() => _dienst.LoeschenAsync(_admin, typeof(Raum), r.Id, r.Version)));
        h.AbgenommenAm = new(2020, 1, 1); Assert.Equal("Pruef_Abgenommen", await Fehler(() => _dienst.SpeichernAsync(_admin, h)));

        Assert.Equal("Pruef_Pflicht", await Fehler(() => Setzen(_fremd, "Heizung", Baustand.Ausgefuehrt)));
        await Assert.ThrowsAsync<KeinZugriffException>(() => Setzen(_hls, "Heizung", Baustand.Ausgefuehrt, "Grund"));
        await Setzen(_fremd, "Heizung", Baustand.Ausgefuehrt, "Ventil getauscht");
        Assert.Contains(await _dienst.ProtokollAsync(_admin, _projekt, r.Id), p => p.Feld == "Ruecknahmegrund" && p.Neu == "Ventil getauscht" && p.Benutzer == "Fremd");
        await _dienst.SpeichernAsync(_admin, e);
    }

    [Fact]
    public async Task Maengel_NummernUndFotos()
    {
        var r = await Raum("1.1.2"); Mangel Neu() => new() { RaumId = r.Id, Gewerk = "Elektro", Beschreibung = "x" };
        var (a, b) = (Neu(), Neu()); await _dienst.AlleSpeichernAsync(_admin, [a, b]); Assert.Equal((4, 5), (a.Nummer, b.Nummer));
        await _dienst.LoeschenAsync(_admin, typeof(Mangel), b.Id, b.Version);
        var c = Neu(); await _dienst.SpeichernAsync(_admin, c); Assert.Equal(6, c.Nummer);  // keine Wiederverwendung
        c.Nummer = 1; c.Beschreibung = "y"; await _dienst.SpeichernAsync(_admin, c); Assert.Equal(6, c.Nummer);
        var p = await _dienst.ProjektAsync(_admin, _projekt); p.Bemerkung = "neu"; await _dienst.SpeichernAsync(_admin, p);

        await _dienst.RolleSetzenAsync(_admin, "f", _projekt, Rolle.Bauleitung, Fachbereich.Keiner);
        Anhang Foto(int? m, int raum) => new() { RaumId = raum, MangelId = m, Dateiname = "f.jpg", Inhaltstyp = "image/jpeg", Inhalt = new() { Daten = [1, 2] } };
        await _dienst.SpeichernAsync(_fremd, Foto(c.Id, r.Id));
        await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.SpeichernAsync(_hls, Foto(c.Id, r.Id)));  // Elektro ist nicht HLS
        await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.SpeichernAsync(_fremd, Foto(null, r.Id)));  // allgemeine Anhänge bleiben der Planung
        var anderer = (await Raum("0.1.2")).Id; await Assert.ThrowsAsync<PruefException>(() => _dienst.SpeichernAsync(_admin, Foto(c.Id, anderer)));
        Assert.Single((await Raum("1.1.2")).Maengel.Single(m => m.Id == c.Id).Fotos);
        foreach (var (daten, typ) in new[] { (new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }, "image/jpeg"), ("<html>"u8.ToArray(), "application/octet-stream") }) // der Inhalt zählt, nicht die Angabe
        {
            var x = new Anhang { RaumId = r.Id, Dateiname = "f.png", Inhaltstyp = "image/png", Inhalt = new() { Daten = daten } }; await _dienst.SpeichernAsync(_admin, x);
            Assert.Equal(typ, (await _dienst.AnhangAsync(_admin, x.Id)).Inhaltstyp);
        }
        Assert.Single((await _dienst.MangelfotosAsync(_leser, _projekt, [c.Id]))[c.Id]);
        Assert.Equal(1, (await _dienst.LoeschvorschauAsync(_admin, typeof(Mangel), c.Id))["Anhang"]);

        var vorlage = (Raum)Raumbuchdienst.Klon(await Raum("0.1.2")); (vorlage.IfcId, vorlage.Lage) = ("3x$_AbCdEfGhIjKlMnOpQr", "[1,2,3]"); await _dienst.SpeichernAsync(_admin, vorlage);
        var id = await _dienst.RaumDuplizierenAsync(_admin, (await Raum("0.1.2")).Id, "0.1.77", "Kopie"); var k = await _dienst.RaumAsync(_admin, id);
        Assert.Equal("[1,2,3]", (await Raum("0.1.2")).Lage); Assert.Null(k.IfcId); Assert.Null(k.Lage); // die Kopie steht nicht im Gebäudemodell
        Assert.Empty(k.Staende); Assert.Empty(k.Maengel); Assert.Empty(k.Pruefergebnisse);
    }

    [Fact]
    public async Task Prozentsaetze_AendernNurAdministratoren()
    {
        await _dienst.RolleSetzenAsync(_admin, "h", _projekt, Rolle.Verwaltung, Fachbereich.Alle);
        var p = await _dienst.ProjektAsync(_hls, _projekt); Assert.Equal((19m, 5m), (p.Mehrwertsteuer, p.Unvorhergesehenes)); // sehen ja
        foreach (var feld in new[] { "Mehrwertsteuer", "Preisanpassung", "Unvorhergesehenes" })
        {
            var x = await _dienst.ProjektAsync(_hls, _projekt); var f = Feld.Von(typeof(Projekt), feld);
            foreach (var wert in new decimal?[] { 7, null }.Where(w => !Equals(w, f.Lesen(x))).ToList()) { f.Schreiben(x, wert); await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.SpeichernAsync(_hls, x)); }
            await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.SammelaendernAsync(_hls, typeof(Projekt), [_projekt], feld, 7m));
        }
        p.Bauherr = "Neu GmbH"; await _dienst.SpeichernAsync(_hls, p); // alles andere bleibt der Verwaltung erlaubt
        var a = await _dienst.ProjektAsync(_admin, _projekt); Assert.Equal(("Neu GmbH", 19m, 5m), (a.Bauherr, a.Mehrwertsteuer, a.Unvorhergesehenes));
        a.Mehrwertsteuer = 7; await _dienst.SpeichernAsync(_admin, a); Assert.Equal(7, (await _dienst.ProjektAsync(_hls, _projekt)).Mehrwertsteuer);
    }

    [Fact]
    public async Task Demodaten_ErneutNachLoeschenLassenZentralpreiseUnveraendert()
    {
        var preis = (await _dienst.ZentralpreiseAsync(_admin))[0]; preis.Einheitspreis = 4711; await _dienst.SpeichernAsync(_admin, preis);
        async Task<List<(int, decimal?)>> Zentral() => [.. (await _dienst.ZentralpreiseAsync(_admin)).Select(p => (p.Id, (decimal?)p.Einheitspreis)).Order()];
        var vorher = await Zentral(); Assert.NotEmpty(vorher);
        await _dienst.LoeschenAsync(_admin, typeof(Projekt), _projekt, (await _dienst.ProjektAsync(_admin, _projekt)).Version);
        var neu = await Demodaten.AnlegenAsync(_dienst, _admin);
        Assert.Equal(vorher, await Zentral());
        await using var db = _fabrik.CreateDbContext(); Assert.Equal(vorher.Count, await db.Preise.CountAsync(p => p.ProjektId == neu)); // das Projekt hat trotzdem seine eigenen Preise
    }

    [Fact]
    public async Task Modelle_RechteErsetzenUndLoeschen()
    {
        var ordner = Path.Combine(_ordner, "modelle"); var dienst = new Raumbuchdienst(_fabrik, new(), new Modellablage(ordner)); var inhalt = "ISO-10303-21;"u8.ToArray();
        Task<int> Ablegen(Nutzer n, string name) => dienst.ModellAblegenAsync(n, _projekt, name, new MemoryStream(inhalt));
        foreach (var n in new[] { _leser, _hls, _fremd }) await Assert.ThrowsAsync<KeinZugriffException>(() => Ablegen(n, "a.ifc")); // HLS darf keine Räume anlegen, also auch kein Modell
        Assert.False(Directory.Exists(ordner));
        var a = await Ablegen(_admin, @"C:\x\a.ifc"); var b = await Ablegen(_admin, "b.ifc"); Assert.Equal(["b.ifc", "a.ifc"], (await dienst.ModelleAsync(_leser, _projekt)).Select(m => m.Dateiname));
        var (m1, pfad) = await dienst.ModellAsync(_leser, a); Assert.Equal((inhalt.Length, "Admin"), (m1.Groesse, m1.Benutzer));
        await using (var gz = new System.IO.Compression.GZipStream(File.OpenRead(pfad), System.IO.Compression.CompressionMode.Decompress)) { var s = new MemoryStream(); await gz.CopyToAsync(s); Assert.Equal(inhalt, s.ToArray()); }
        await Assert.ThrowsAsync<KeinZugriffException>(() => dienst.ModellAsync(_fremd, a)); await Assert.ThrowsAsync<KeinZugriffException>(() => dienst.ModelleAsync(_fremd, _projekt));
        // Gleicher Name: neue Fassung, die alte Datei verschwindet
        var c = await Ablegen(_admin, "a.ifc"); Assert.False(File.Exists(pfad)); Assert.Equal(2, Directory.GetFiles(ordner).Length); await Assert.ThrowsAsync<NichtGefundenException>(() => dienst.ModellAsync(_admin, a));
        await Assert.ThrowsAsync<KeinZugriffException>(() => dienst.ModellLoeschenAsync(_leser, b)); await dienst.ModellLoeschenAsync(_admin, b); Assert.Single(Directory.GetFiles(ordner));
        // Datei fehlt, etwa nach dem Zurückspielen einer Sicherung
        var (m2, p2) = await dienst.ModellAsync(_admin, c); File.Move(p2, p2 + ".weg"); await Assert.ThrowsAsync<NichtGefundenException>(() => dienst.ModellAsync(_admin, c)); File.Move(p2 + ".weg", p2);
        Assert.Equal(1, (await dienst.LoeschvorschauAsync(_admin, typeof(Projekt), _projekt))["Gebaeudemodell"]);
        await dienst.LoeschenAsync(_admin, typeof(Projekt), _projekt, (await dienst.ProjektAsync(_admin, _projekt)).Version); Assert.Empty(Directory.GetFiles(ordner));
    }

    [Fact]
    public async Task Pruefpunkt_AenderungLaesstNachweiseUnveraendert()
    {
        var k = (await _dienst.KatalogAsync()).First(x => x.Art == "Pruefpunkt" && x.Gewerk == "Maler"); var alt = k.TextDe;
        k.TextDe = "geändert"; await _dienst.KatalogSpeichernAsync(_admin, k);
        await _dienst.KatalogSpeichernAsync(_admin, new() { Art = "Pruefpunkt", Schluessel = "MA-9", TextDe = "neu", Gewerk = "Maler" });
        var liste = Baustelle.Checkliste(await Raum("0.1.2"), "Maler", new(await _dienst.KatalogAsync()));
        Assert.Contains(liste, z => z.Ergebnis?.TextDe == alt); Assert.DoesNotContain(liste, z => z.Schluessel == "MA-9" || z.Ergebnis?.TextDe == "geändert");
        await Assert.ThrowsAsync<PruefException>(() => _dienst.KatalogSpeichernAsync(_admin, new() { Art = "Pruefpunkt", Schluessel = "MA-10", TextDe = "ohne Gewerk" }));
    }

    [Fact]
    public async Task Bedarf_IstEindeutigUndErzeugtRaeumeGanzOderGarNicht()
    {
        var p = await _dienst.ProjektAsync(_admin, _projekt); var t = p.Raumtypen.Single(x => x.Name == "Büro Standard"); var g = p.Gebaeude[0]; var eg = g.Geschosse.Single(x => x.Kurz == "EG");
        var z = Bedarfsrechnung.Von(p).Single(x => x.Typ?.Id == t.Id);
        Assert.Equal((12, 9, 3, 180m), (z.SollAnzahl, z.IstAnzahl, z.Fehlend, z.SollFlaeche!.Value));
        Assert.Equal("Pruef_Doppelt", (await Assert.ThrowsAsync<PruefException>(() => _dienst.SpeichernAsync(_admin, new Bedarf { ProjektId = _projekt, RaumtypId = t.Id }))).Meldungen[0].Schluessel);

        var alt = g.Raeume.Select(r => r.Nummer).ToList();
        var neu = Bedarfsrechnung.Erzeugen(t, g.Id, eg.Id, null, "0.1", 3, alt);
        Assert.Equal(["0.1.12", "0.1.13", "0.1.14"], neu.Select(r => r.Nummer)); // vorhanden bis 0.1.11
        await _dienst.SpeichernAsync(_admin, new Raum { GebaeudeId = g.Id, GeschossId = eg.Id, Nummer = "0.1.13", Bezeichnung = "schneller" });
        await Assert.ThrowsAsync<PruefException>(() => _dienst.AlleSpeichernAsync(_admin, neu));
        Assert.DoesNotContain((await _dienst.ProjektAsync(_admin, _projekt)).Gebaeude[0].Raeume, r => r.Nummer == "0.1.12");
        await _dienst.AlleSpeichernAsync(_admin, Bedarfsrechnung.Erzeugen(t, g.Id, eg.Id, null, "0.1", 3, [.. alt, "0.1.13"]));
        Assert.Equal(0, Bedarfsrechnung.Von(await _dienst.ProjektAsync(_admin, _projekt)).Single(x => x.Typ?.Id == t.Id).Fehlend);
        var r14 = await Raum("0.1.14"); Assert.Equal(((decimal?)null, (int?)null, (decimal?)null, Flaechenart.NUF2, (bool?)null), (r14.Flaeche, r14.HoeheMm, r14.TempWinter, r14.Flaechenart, r14.Barrierefrei));
        var soll = SollIst.Vergleichen(r14, await _dienst.ProjektAsync(_admin, _projekt)); Assert.All(soll, x => Assert.Equal(Erfuellung.Offen, x.Zustand)); // geplant ist noch nichts
        Assert.Equal((15m, Sollherkunft.Bedarf), soll.Where(x => x.Feld == "MinFlaeche").Select(x => ((decimal)x.Soll, x.Herkunft)).Single());

        Assert.Equal(1, (await _dienst.LoeschvorschauAsync(_admin, typeof(Raumtyp), t.Id))["Bedarf"]);
        await _dienst.LoeschenAsync(_admin, typeof(Raumtyp), t.Id, t.Version);
        Assert.Single((await _dienst.ProjektAsync(_admin, _projekt)).Bedarfe);
    }

    [Fact]
    public async Task Fristen_SammelnUndGemeinsamErledigen()
    {
        async Task<List<Frist>> F() => Fristen.Von(await _dienst.FristbauteileAsync(_admin, _projekt), DateOnly.FromDateTime(DateTime.Today), new([]));
        var alle = await F();
        Assert.Equal(3, alle.Count(f => f.Satz is Tuer));                                  // Türen verbinden zwei Räume und stehen einmal da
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
        await using var db = _fabrik.CreateDbContext(); Assert.Equal(2, await db.Set<Wartung>().CountAsync()); // Laborabzug und Rauchabzugsanlage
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
        var r = await Raum("1.1.2");
        var v = await _dienst.LoeschvorschauAsync(_admin, typeof(Raum), r.Id);
        Assert.Equal((4, 1, 1, 1), (v["Wand"], v["Fenster"], v["Tuerseite"], v["Leuchte"]));
        await _dienst.LoeschenAsync(_admin, typeof(Raum), r.Id, r.Version);
        await using var db = _fabrik.CreateDbContext();
        Assert.False(await db.Waende.AnyAsync(w => w.RaumId == r.Id));
        Assert.Equal(13, await db.Tueren.CountAsync());                                   // Türen bleiben, nur die Seite entfällt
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
        var q = await Raum("1.1.2"); var s = q.Waende.FindIndex(w => w.Nummer == "S"); q.Umriss = "[[0,0,0],[1,0,0],[1,1,0]]"; q.Waende[s].KanteNr = 2; q.Waende[s].Fenster[0].AbstandMm = 350;
        await _dienst.AlleSpeichernAsync(_admin, [q, q.Waende[s], q.Waende[s].Fenster[0]]);
        var id = await _dienst.RaumDuplizierenAsync(_admin, q.Id, "1.1.3", "Labor 2");
        var k = await _dienst.RaumAsync(_admin, id);
        Assert.Equal((4, "1.1.3.1", 0, 5), (k.Waende.Count, k.Waende[s].Fenster[0].Nummer, k.Waende.Sum(w => w.Tuerseiten.Count), k.Waende.Sum(w => w.Medienanschluesse.Count)));
        Assert.Equal((q.Umriss, 2, 350), (k.Umriss, k.Waende[s].KanteNr, k.Waende[s].Fenster[0].AbstandMm)); // gleiche Form und Lage
        Assert.Null(k.Ausstattungen[0].Inventarnummer);
        Assert.Empty(k.Ausstattungen[0].Wartungen);
    }

    /// <summary>Jede Art, die ein Kennzeichen trägt, muss die Prüfung kennen. Sonst bliebe ein doppeltes unbemerkt.</summary>
    [Fact]
    public async Task Kennzeichen_NurEinmalJeProjektUeberAlleArten()
    {
        async Task<List<IGekennzeichnet>> Alle() => [.. Kennzeichnung.Alle(new(await _dienst.ProjektAsync(_admin, _projekt), await _dienst.RaeumeAsync(_admin, _projekt), await _dienst.TuerenAsync(_admin, _projekt), new(await _dienst.KatalogAsync())))];
        var arten = typeof(Raum).Assembly.GetTypes().Where(t => t.IsClass && t.IsAssignableTo(typeof(IGekennzeichnet))).ToList();
        async Task Setzen(IGekennzeichnet x, string? k) { var s = Raumbuchdienst.Klon((Datensatz)x); s.GetType().GetProperty("Kennzeichen")!.SetValue(s, k); await _dienst.SpeichernAsync(_admin, s); }

        var raum = await Raum("0.1.2"); var geprueft = new List<Type>();
        foreach (var x in (await Alle()).DistinctBy(x => x.GetType()))
        {
            await Setzen(x, "=A1+EG-X"); var anderer = x is Raum { Id: var id } && id == raum.Id ? await Raum("0.1.1") : await Raum("0.1.2");
            var ex = await Assert.ThrowsAsync<PruefException>(() => Setzen(anderer, " =A1+EG-X ")); Assert.Equal(("Kennzeichen", "Pruef_KennzeichenDoppelt"), (ex.Meldungen[0].Feld, ex.Meldungen[0].Schluessel));
            var neu = (await Alle()).First(y => y.GetType() == x.GetType() && y.Id == x.Id); await Setzen(neu, "=A1+EG-Y"); // der Satz selbst ist kein Doppel
            await Setzen((await Alle()).First(y => y.GetType() == x.GetType() && y.Id == x.Id), null); geprueft.Add(x.GetType());
        }
        Assert.Equal(arten.Select(t => t.Name).Order(), geprueft.Select(t => t.Name).Order());

        // Kopien übernehmen die Klasse, aber nicht das Kennzeichen; ein anderes Projekt ist unabhängig
        var q = (Raum)Raumbuchdienst.Klon(await Raum("0.1.2")); (q.Kennzeichen, q.Klasse) = ("R1", "K-10"); await _dienst.SpeichernAsync(_admin, q);
        var kopie = await _dienst.RaumAsync(_admin, await _dienst.RaumDuplizierenAsync(_admin, q.Id, "0.1.78", "Kopie")); Assert.Equal((null, "K-10"), (kopie.Kennzeichen, kopie.Klasse));
        var p = new Projekt { Name = "Zweites" }; await _dienst.SpeichernAsync(_admin, p); await _dienst.SpeichernAsync(_admin, new Gebaeude { ProjektId = p.Id, Kurz = "B", Name = "B", Kennzeichen = "R1" });
    }

    private async Task<Raumeinheit> Treppenhaus() => (await _dienst.ProjektAsync(_admin, _projekt)).Gebaeude[0].Raumeinheiten.Single(e => e.Kurz == "TH-01");
    private static async Task<string> Schluessel(Func<Task> tun) => (await Assert.ThrowsAsync<PruefException>(tun)).Meldungen[0] is var m ? $"{m.Feld} {m.Schluessel}" : "";

    [Fact]
    public async Task Raumeinheit_BezuegeEindeutigkeitUndLoeschen()
    {
        var e = await Treppenhaus(); Assert.Equal("Hauptgebäude", e.Gebaeude!.Name);
        Assert.Equal("Kurz Pruef_Doppelt", await Schluessel(() => _dienst.SpeichernAsync(_admin, new Raumeinheit { GebaeudeId = e.GebaeudeId, Kurz = "TH-01", Name = "x" })));
        var b = new Gebaeude { ProjektId = _projekt, Kurz = "B", Name = "Nebengebäude" }; await _dienst.SpeichernAsync(_admin, b);
        var dort = new Raumeinheit { GebaeudeId = b.Id, Kurz = "TH-01", Name = "Treppenhaus im anderen Gebäude" }; await _dienst.SpeichernAsync(_admin, dort);
        var r = await Raum("TH-01-EG"); Assert.Equal(e.Id, r.RaumeinheitId); Assert.Equal("TH-01", r.Raumeinheit!.Kurz);
        var k = (Raum)Raumbuchdienst.Klon(r); k.RaumeinheitId = dort.Id; Assert.Equal("RaumeinheitId Pruef_Ungueltig", await Schluessel(() => _dienst.SpeichernAsync(_admin, k)));
        var um = (Raumeinheit)Raumbuchdienst.Klon(e); um.GebaeudeId = b.Id; um.Kurz = "TH-02"; Assert.Equal("GebaeudeId Pruef_Ungueltig", await Schluessel(() => _dienst.SpeichernAsync(_admin, um)));

        Assert.Equal(" Pruef_NochRaeume", await Schluessel(() => _dienst.LoeschenAsync(_admin, typeof(Raumeinheit), e.Id, e.Version)));
        var v = await _dienst.LoeschvorschauAsync(_admin, typeof(Raumeinheit), e.Id); Assert.Equal((1, 1), (v["Ausstattung"], v["Wartung"]));
        var haus = await _dienst.LoeschvorschauAsync(_admin, typeof(Gebaeude), e.GebaeudeId); Assert.Equal((2, 2, 1), (haus["Ausstattung"], haus["Wartung"], haus["Raumeinheit"]));
        foreach (var nr in new[] { "TH-01-UG", "TH-01-EG", "TH-01-OG1" }) { var x = (Raum)Raumbuchdienst.Klon(await Raum(nr)); x.RaumeinheitId = null; await _dienst.SpeichernAsync(_admin, x); }
        await _dienst.LoeschenAsync(_admin, typeof(Raumeinheit), e.Id, e.Version);
        await using (var db = _fabrik.CreateDbContext()) Assert.Equal((1, 1), (await db.Ausstattungen.CountAsync(), await db.Set<Wartung>().CountAsync()));
        // Mit dem Gebäude verschwinden auch Einheiten, denen Räume zugeordnet sind
        await _dienst.SpeichernAsync(_admin, new Geschoss { GebaeudeId = b.Id, Kurz = "EG", Name = "EG" }); var eg = (await _dienst.ProjektAsync(_admin, _projekt)).Gebaeude.Single(g => g.Id == b.Id).Geschosse[0];
        await _dienst.AlleSpeichernAsync(_admin, [.. Raumeinheiten.Erzeugen(dort, [(eg, "TH-01-EG")])]); await _dienst.LoeschenAsync(_admin, typeof(Gebaeude), b.Id, b.Version);
        await using (var db = _fabrik.CreateDbContext()) Assert.Equal(0, await db.Raumeinheiten.CountAsync());
    }

    [Fact]
    public async Task Raumeinheit_RechteKostenUndKonflikt()
    {
        var e = await Treppenhaus(); var a = Assert.Single(e.Ausstattungen); Assert.Equal(240, a.Wartungen.Single().Kosten);
        Assert.Null((await _dienst.ProjektAsync(_hls, _projekt)).Gebaeude[0].Raumeinheiten[0].Ausstattungen[0].Wartungen[0].Kosten);
        Assert.All((await _dienst.FristbauteileAsync(_hls, _projekt)).OfType<Ausstattung>().Where(x => x.RaumeinheitId == e.Id), x => { Assert.Equal("A", x.Raumeinheit!.Gebaeude!.Kurz); Assert.Null(x.Wartungen.Single().Kosten); });
        Assert.Contains(await _dienst.FristbauteileAsync(_admin, _projekt), x => x is Ausstattung y && y.Id == a.Id);
        Task Umbenennen(Nutzer n, Raumeinheit x, string name) { var k = (Raumeinheit)Raumbuchdienst.Klon(x); k.Name = name; return _dienst.SpeichernAsync(n, k); }
        await Assert.ThrowsAsync<KeinZugriffException>(() => Umbenennen(_hls, e, "HLS")); // Architektur
        await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.SpeichernAsync(_hls, new Ausstattung { RaumeinheitId = e.Id, Bezeichnung = "x" })); // Ausstattung
        await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.SpeichernAsync(_fremd, new Wartung { AusstattungId = a.Id, Beschreibung = "x" }));
        await Umbenennen(_admin, e, "Erster"); Assert.Equal("Erster", ((Raumeinheit)(await Assert.ThrowsAsync<KonfliktException>(() => Umbenennen(_admin, e, "Zweiter"))).Aktuell).Name);
        await _dienst.SpeichernAsync(_admin, new Wartung { AusstattungId = a.Id, Beschreibung = "neu" }); Assert.Equal(2, (await Treppenhaus()).Ausstattungen[0].Wartungen.Count);
        var r = await Raum("0.1.2"); var beide = (Ausstattung)Raumbuchdienst.Klon(a); beide.RaumId = r.Id; Assert.Equal("RaumeinheitId Pruef_RaumOderEinheit", await Schluessel(() => _dienst.SpeichernAsync(_admin, beide)));
    }

    [Fact]
    public async Task Raumeinheit_EntstehtMitRaeumenInEinemZugUndWirdNichtDupliziert()
    {
        var g = (await _dienst.ProjektAsync(_admin, _projekt)).Gebaeude[0]; var e = new Raumeinheit { GebaeudeId = g.Id, Kurz = "AU-1", Name = "Aufzug", Art = Raumeinheitsart.Aufzugsschacht };
        var raeume = Raumeinheiten.Erzeugen(e, g.Geschosse.Select(x => (x, Raumeinheiten.Nummer(e, x)))); foreach (var r in raeume) r.Raumeinheit = e;
        await _dienst.AlleSpeichernAsync(_admin, [e, .. raeume, new Ausstattung { Raumeinheit = e, Bezeichnung = "Antrieb" }]);
        var p = await _dienst.ProjektAsync(_admin, _projekt); e = p.Gebaeude[0].Raumeinheiten.Single(x => x.Kurz == "AU-1"); Assert.Equal(("UG – OG1", "Antrieb"), (Raumeinheiten.Masse(p, e).VonBis, e.Ausstattungen[0].Bezeichnung));
        var kopie = await _dienst.RaumAsync(_admin, await _dienst.RaumDuplizierenAsync(_admin, (await Raum("AU-1-EG")).Id, "AU-1-EG-2", "Kopie")); Assert.Null(kopie.RaumeinheitId);
        // Eine schon vergebene Nummer verhindert alle Räume, nicht nur diesen
        var th = await Treppenhaus(); await Assert.ThrowsAsync<PruefException>(() => _dienst.AlleSpeichernAsync(_admin, [.. Raumeinheiten.Erzeugen(th, [(g.Geschosse[0], "frei"), (g.Geschosse[1], "AU-1-EG")])]));
        Assert.DoesNotContain((await _dienst.ProjektAsync(_admin, _projekt)).Gebaeude[0].Raeume, r => r.Nummer == "frei");
        // Das Soll eigener Merkmale zählt an der Einheit wie am Raumtyp
        var k = (Raumeinheit)Raumbuchdienst.Klon(th); Eigenmerkmale.Schreiben(k, "Nutzlast", 5m); await _dienst.SpeichernAsync(_admin, k);
        Assert.Contains((await _dienst.ProtokollAsync(_admin, _projekt, null)), x => x is { Art: "Raumeinheit", Feld: "M_Nutzlast", Neu: "5", Titel: "TH-01" });
        Assert.Contains(SollIst.Vergleichen(await Raum("TH-01-EG"), await _dienst.ProjektAsync(_admin, _projekt)), z => z is { Feld: "M_Nutzlast", Herkunft: Sollherkunft.Raumeinheit, Zustand: Erfuellung.Offen });
        var stand = await _dienst.StandSpeichernAsync(_admin, _projekt, "mit Einheiten"); var daten = Standdaten.Entpacken((await _dienst.StandAsync(_admin, _projekt, stand)).Inhalt!.Daten);
        Assert.Equal(6800, daten.Kosten.Single(z => z.RaumeinheitId == th.Id).Betrag);
    }

    [Fact]
    public async Task Protokoll_NenntFeldAltNeu()
    {
        var r = await Raum("0.1.2"); r.HoeheMm = 3000; await _dienst.SpeichernAsync(_admin, r);
        var e = (await _dienst.ProtokollAsync(_leser, _projekt, r.Id))[0];
        Assert.Equal(("HoeheMm", "2800", "3000", "Admin"), (e.Feld, e.Alt, e.Neu, e.Benutzer));
    }

    [Fact]
    public async Task Projektstand_OhneKostenrechtOhneBetraege_NurVerwaltungLoescht()
    {
        var id = await _dienst.StandSpeichernAsync(_hls, _projekt, " Mein Stand ");
        await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.StandSpeichernAsync(_leser, _projekt, "x"));
        await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.StaendeAsync(_fremd, _projekt));
        await Assert.ThrowsAsync<PruefException>(() => _dienst.StandSpeichernAsync(_admin, _projekt, " "));
        var (voll, ohne) = (await _dienst.StandAsync(_admin, _projekt, id), await _dienst.StandAsync(_hls, _projekt, id));
        Assert.Equal("Mein Stand", voll.Name); Assert.True(voll.Netto > 0); Assert.NotEmpty(Standdaten.Entpacken(voll.Inhalt!.Daten).Kosten);
        Assert.Null(ohne.Netto); var d = Standdaten.Entpacken(ohne.Inhalt!.Daten); Assert.Empty(d.Kosten); Assert.NotEmpty(d.Mengen);
        Assert.All(await _dienst.StaendeAsync(_leser, _projekt), s => Assert.Null(s.Einzelkosten));
        await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.StandLoeschenAsync(_hls, _projekt, id));
        await _dienst.StandLoeschenAsync(_admin, _projekt, id);
        await Assert.ThrowsAsync<NichtGefundenException>(() => _dienst.StandAsync(_admin, _projekt, id));
    }

    [Fact]
    public async Task Ausschreibung_BleibtEingefroren_UndBrauchtKostenrecht()
    {
        var preise = (await _dienst.ProjektAsync(_admin, _projekt)).Preise; var p = preise.Single(x => x.Bezeichnung == "Sockelleiste");
        var id = await _dienst.AusschreibungAnlegenAsync(_admin, _projekt, " Boden ", [Baustelle.Bodenbelag]);
        var (kopf, gruppen) = await _dienst.AusschreibungAsync(_admin, _projekt, id);
        Assert.Equal(("Boden", 32, gruppen.Single().Positionen.Count), (kopf.Name, kopf.Kennung.Length, kopf.Positionen)); Assert.Equal(Baustelle.Bodenbelag, gruppen.Single().Gewerk);
        var vorher = gruppen.Single().Positionen.Single(l => l.PreisId == p.Id); Assert.Equal(p.Einheitspreis, vorher.Preis);
        // Angebotspreis übernehmen: das Projekt ändert sich, die Ausschreibung nicht
        var angebot = new Angebot("Muster", new(2026, 5, 4), [kopf.Kennung], false, [new(vorher.Oz, p.Einheitspreis + 1.125m)]);
        var zeilen = Angebotsabgleich.Vergleichen(gruppen, angebot, preise);
        await _dienst.AlleSpeichernAsync(_admin, Angebotsabgleich.Uebernehmen(zeilen, angebot.Datum!.Value));
        var neu = (await _dienst.ProjektAsync(_admin, _projekt)).Preise.Single(x => x.Id == p.Id);
        Assert.Equal((p.Einheitspreis + 1.125m, new DateOnly(2026, 5, 4), p.Langtext, p.Kostengruppe), (neu.Einheitspreis, neu.Preisstand, neu.Langtext, neu.Kostengruppe));
        Assert.Equal(vorher, (await _dienst.AusschreibungAsync(_admin, _projekt, id)).Gruppen.Single().Positionen.Single(l => l.PreisId == p.Id));
        // Derselbe Vergleich ein zweites Mal: der Preis wurde inzwischen geändert
        await Assert.ThrowsAsync<KonfliktException>(() => _dienst.AlleSpeichernAsync(_admin, Angebotsabgleich.Uebernehmen(zeilen, new(2026, 6, 1))));

        foreach (var n in new[] { _hls, _leser, _fremd })
        {
            await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.AusschreibungenAsync(n, _projekt)); await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.AusschreibungAsync(n, _projekt, id));
            await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.AusschreibungAnlegenAsync(n, _projekt, "x", [""])); await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.AusschreibungLoeschenAsync(n, _projekt, id));
        }
        // Mit Kostenhaken: Lesen darf laden, Planung auch anlegen, löschen nur die Verwaltung
        await _dienst.RolleSetzenAsync(_admin, "l", _projekt, Rolle.Lesen, Fachbereich.Alle, true); await _dienst.RolleSetzenAsync(_admin, "h", _projekt, Rolle.Planung, Fachbereich.HLS, true);
        Assert.Single(await _dienst.AusschreibungenAsync(_leser, _projekt)); await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.AusschreibungAnlegenAsync(_leser, _projekt, "x", [Baustelle.Bodenbelag]));
        await _dienst.AusschreibungAnlegenAsync(_hls, _projekt, "x", [Baustelle.Bodenbelag]); await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.AusschreibungLoeschenAsync(_hls, _projekt, id));
        Assert.Equal("Pruef_KeineLeistungen", (await Assert.ThrowsAsync<PruefException>(() => _dienst.AusschreibungAnlegenAsync(_admin, _projekt, "x", ["gibt es nicht"]))).Meldungen[0].Schluessel);
        await _dienst.AusschreibungLoeschenAsync(_admin, _projekt, id); await Assert.ThrowsAsync<NichtGefundenException>(() => _dienst.AusschreibungAsync(_admin, _projekt, id));
        var pr = await _dienst.ProjektAsync(_admin, _projekt); await _dienst.LoeschenAsync(_admin, typeof(Projekt), pr.Id, pr.Version);
        await using var db = _fabrik.CreateDbContext(); Assert.Equal(0, await db.Ausschreibungen.CountAsync() + await db.Set<AusschreibungInhalt>().CountAsync());
    }

    [Fact]
    public async Task Projektstand_AutomatischNurNachAenderungenUndAusgeduennt()
    {
        var tag = DateTime.Today.AddHours(12).ToUniversalTime();
        await using (var db = _fabrik.CreateDbContext()) await db.Projektstaende.ExecuteDeleteAsync();
        Assert.Equal(1, await _dienst.StaendeAutomatischAsync(tag.AddDays(1)));
        Assert.Equal(0, await _dienst.StaendeAutomatischAsync(tag.AddDays(1).AddHours(1))); // höchstens einer am Tag
        Assert.Equal(0, await _dienst.StaendeAutomatischAsync(tag.AddDays(2)));             // nichts geändert
        await using (var db = _fabrik.CreateDbContext())
        {
            foreach (var (monat, t) in new[] { (1, 3), (1, 20), (2, 5) }) db.Add(new Projektstand { ProjektId = _projekt, ZeitUtc = new(2020, monat, t, 12, 0, 0, DateTimeKind.Utc), Inhalt = new() });
            db.Add(new Projektstand { ProjektId = _projekt, Name = "bleibt", ZeitUtc = new(2020, 1, 4, 12, 0, 0, DateTimeKind.Utc), Inhalt = new() });
            db.Protokoll.Add(new() { ProjektId = _projekt, ZeitUtc = tag.AddDays(2) }); await db.SaveChangesAsync();
        }
        Assert.Equal(1, await _dienst.StaendeAutomatischAsync(tag.AddDays(3)));
        Assert.Equal([(1, 4), (1, 20), (2, 5)], (await _dienst.StaendeAsync(_admin, _projekt)).Where(s => s.ZeitUtc.Year == 2020).Select(s => (s.ZeitUtc.Month, s.ZeitUtc.Day)));
    }

    [Fact]
    public async Task Protokoll_ZeitraumSchliesstBeideTageEin()
    {
        var heute = DateOnly.FromDateTime(DateTime.Today);
        Assert.NotEmpty(await _dienst.ProtokollAsync(_admin, _projekt, null, 5, heute.AddDays(-1), heute));
        Assert.Empty(await _dienst.ProtokollAsync(_admin, _projekt, null, 5, heute.AddDays(1)));
        Assert.Empty(await _dienst.ProtokollAsync(_admin, _projekt, null, 5, null, heute.AddDays(-2)));
    }

    [Fact]
    public async Task Sicherung_LaesstSichZurueckspielen()
    {
        var s = await Datenbankpflege.SichernAsync(Datei, _ordner);
        var r = await Raum("1.1.2"); await _dienst.LoeschenAsync(_admin, typeof(Raum), r.Id, r.Version);
        SqliteConnection.ClearAllPools();
        await Datenbankpflege.ZurueckspielenAsync(s, Datei, _ordner);
        Assert.Equal(r.Bezeichnung, (await Raum("1.1.2")).Bezeichnung);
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
