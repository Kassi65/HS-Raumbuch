using System.Globalization;
using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using HubeSoft.Raumbuch.Ausgabe;
using HubeSoft.Raumbuch.Daten;
using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xbim.Ifc4;
using Xbim.Ifc4.Interfaces;
using Xbim.IO.Memory;

namespace HubeSoft.Raumbuch.Tests;

public sealed class Bestand : IAsyncLifetime
{
    private readonly string _ordner = Directory.CreateTempSubdirectory("hsrb-exp-").FullName;
    private sealed class Fabrik(string datei) : IDbContextFactory<RaumbuchKontext>
    {
        public RaumbuchKontext CreateDbContext() => new(new DbContextOptionsBuilder<RaumbuchKontext>().UseSqlite(RaumbuchKontext.Verbindung(datei)).Options);
    }
    public Raumbuchdienst Dienst { get; private set; } = null!;
    public Nutzer Admin { get; } = new("a", "Admin");
    public int Projekt { get; private set; }

    public async Task InitializeAsync()
    {
        var datei = Path.Combine(_ordner, "t.db"); var f = new Fabrik(datei);
        await using (var db = f.CreateDbContext()) { await Datenbankpflege.VorbereitenAsync(db, datei, _ordner); db.Users.Add(new() { Id = "a", UserName = "a", Anzeigename = "Admin", IstAdmin = true }); await db.SaveChangesAsync(); }
        Dienst = new(f, new()); Projekt = await Demodaten.AnlegenAsync(Dienst, Admin);
    }
    public Task DisposeAsync() { SqliteConnection.ClearAllPools(); Directory.Delete(_ordner, true); return Task.CompletedTask; }
    public async Task<Projektdaten> Daten(bool kosten = true) => new(await Dienst.ProjektAsync(Admin, Projekt), await Dienst.RaeumeAsync(Admin, Projekt), await Dienst.TuerenAsync(Admin, Projekt), new(await Dienst.KatalogAsync()), kosten);
}

public sealed class AusgabeTests(Bestand b) : IClassFixture<Bestand>
{
    private static void Sprache(string s) { CultureInfo.CurrentUICulture = new(s); CultureInfo.CurrentCulture = CultureInfo.CreateSpecificCulture(s); }
    private static string? Ablage => Environment.GetEnvironmentVariable("HSRB_AUSGABE");
    private static void Ablegen(string name, byte[] inhalt) { if (Ablage is { } o) File.WriteAllBytes(Path.Combine(o, name), inhalt); }

    [Fact]
    public async Task Raumeinheit_InIfcJsonUndRaumblatt()
    {
        Sprache("de"); var d = await b.Daten(kosten: false); var inhalt = Ifc.Schreiben(d); using var m = new MemoryModel(new EntityFactoryIfc4()); m.LoadStep21(new MemoryStream(inhalt), inhalt.Length);
        Dictionary<string, object> Satz(IIfcObject o, string name) => o.IsDefinedBy.Select(x => x.RelatingPropertyDefinition).OfType<IIfcPropertySet>().Single(s => s.Name == name).HasProperties.OfType<IIfcPropertySingleValue>().ToDictionary(e => e.Name.ToString(), e => e.NominalValue.Value);
        var zone = m.Instances.OfType<IIfcZone>().Single(z => z.Name == "TH-01"); Assert.Equal(("Treppenhaus Nord", "Treppenhaus"), (zone.LongName.ToString(), zone.ObjectType.ToString()));
        Assert.Equal(["TH-01-EG", "TH-01-OG1", "TH-01-UG"], zone.IsGroupedBy.SelectMany(g => g.RelatedObjects).OfType<IIfcSpace>().Select(x => x.Name.ToString()!).Order(StringComparer.Ordinal));
        Assert.Equal("Öffnung an der obersten Stelle", Satz(zone, "HSRaumbuch_Rauch")["SollRauchableitung"]); Assert.Equal(9700L, Satz(zone, "HSRaumbuch_Stamm")["GesamthoeheMm"]); Assert.Equal("F 90", Satz(zone, "HSRaumbuch_Soll")["SollBrandschutz"]);
        var raum = m.Instances.OfType<IIfcSpace>().Single(x => x.Name == "TH-01-EG"); Assert.Equal("TH-01", Satz(raum, "HSRaumbuch_Raumeinheit")["Kurz"]); Assert.Equal("F 90", Satz(raum, "HSRaumbuch_Soll")["SollBrandschutz"]);
        var anlage = m.Instances.OfType<IIfcFurnishingElement>().Single(x => x.Name == "Rauchabzugsanlage"); Assert.IsAssignableFrom<IIfcBuilding>(Assert.Single(anlage.ContainedInStructure).RelatingStructure);

        using var j = JsonDocument.Parse(Textausgabe.Json(d)); var g = j.RootElement.GetProperty("Gebaeude")[0]; var e = g.GetProperty("Raumeinheiten")[0]; Assert.Equal("Rauchabzugsanlage", e.GetProperty("Ausstattungen")[0].GetProperty("Bezeichnung").GetString());
        var og = g.GetProperty("Raeume").EnumerateArray().Single(r => r.GetProperty("Nummer").GetString() == "TH-01-OG1"); Assert.Equal(e.GetProperty("Id").GetInt32(), og.GetProperty("RaumeinheitId").GetInt32());
        Assert.Contains(og.GetProperty("GeltendesSoll").EnumerateArray(), x => (x.GetProperty("Feld").GetString(), x.GetProperty("Soll").ToString(), x.GetProperty("Herkunft").GetString(), x.GetProperty("Zustand").GetString()) == ("SollBrandschutz", "F 90", "Raumeinheit", "Abweichung"));
        Assert.DoesNotContain("240", e.GetRawText()); // Kosten der Wartung ohne Recht

        var r1 = d.Raeume.Single(r => r.Nummer == "TH-01-OG1"); Assert.Contains("TH-01 Treppenhaus Nord", Merkmale.Ort(r1, true)); Assert.Contains(Merkmale.Solltabelle(d, r1).Zeilen, z => z.SequenceEqual(["Brandschutz gefordert", "F 90", "Raumeinheit", "F 30", "Abweichung"]));
        Ablegen("raumblatt-einheit.pdf", Pdf.Raumblatt(d with { Raeume = [r1], Einheiten = [] })); Ablegen("raumblatt-einheit.docx", Word.Raumblatt(d with { Raeume = [r1], Einheiten = [] }));
    }

    [Fact]
    public async Task Vorlage_RaumeinheitMitRaeumenUndAusstattung()
    {
        Sprache("de"); var d = await b.Daten(); byte[] Mappe(Action<Func<string, IXLWorksheet>, Func<IXLWorksheet, string, int>> tun)
        {
            using var wb = new XLWorkbook(new MemoryStream(Excel.Vorlage(d, leer: false))); tun(n => wb.Worksheets.Single(w => w.Cell(1, 1).GetString() == "#" + n), (w, n) => w.Row(1).CellsUsed().Single(c => c.GetString() == n).Address.ColumnNumber);
            using var s = new MemoryStream(); wb.SaveAs(s); return s.ToArray();
        }
        List<Importzeile> Lesen(byte[] x) => [.. Import.Lesen(new MemoryStream(x), d, Raumbuchdienst.Klon).Where(z => z.Art != Importart.Unveraendert)];
        var z = Lesen(Mappe((blatt, sp) =>
        {
            void Neu(string name, params (string Spalte, string Wert)[] werte) { var w = blatt(name); var zeile = w.LastRowUsed()!.RowNumber() + 1; foreach (var (s, t) in werte) w.Cell(zeile, sp(w, s)).SetValue(t); }
            Neu("Raumeinheit", ("Kurz", "AU-1"), ("Name", "Aufzug"), ("Art", "Aufzugsschacht"), ("SollBrandschutz", "F 90"));
            Neu("Raum", ("Geschoss", "EG"), ("Raumeinheit", "AU-1"), ("Nummer", "AU-1-EG"), ("Bezeichnung", "Aufzug"));
            Neu("Ausstattung", ("Raumeinheit", "Aufzug"), ("Bezeichnung", "Antrieb"));
            Neu("Wartung", ("Raumeinheit", "AU-1"), ("Bauteil", "Antrieb"), ("Datum", "01.02.2026"), ("Beschreibung", "Prüfung"));
            Neu("Ausstattung", ("Raumeinheit", "TH-01"), ("RaumNummer", "0.1.2"), ("Bezeichnung", "beides"));
            Neu("Raum", ("Geschoss", "EG"), ("Raumeinheit", "TH-99"), ("Nummer", "x"), ("Bezeichnung", "x"));
            var w = blatt("Raum"); var flur = w.Column(sp(w, "Nummer")).CellsUsed().Single(c => c.GetString() == "0.1.1").Address.RowNumber; w.Cell(flur, sp(w, "Raumeinheit")).SetValue("AU-1");
            var og = w.Column(sp(w, "Nummer")).CellsUsed().Single(c => c.GetString() == "TH-01-OG1").Address.RowNumber; w.Cell(og, sp(w, "Raumeinheit")).Clear();
        }));
        Assert.Equal((4, 2, 2), (z.Count(x => x.Art == Importart.Neu), z.Count(x => x.Art == Importart.Geaendert), z.Count(x => x.Art == Importart.Fehler)));
        Assert.Contains(z, x => x.Einzelheiten.Contains(Texte.T("Pruef_RaumOderEinheit"))); Assert.Contains(z, x => x.Einzelheiten.Contains(Texte.F("I_VerweisFehlt", "TH-99")));
        var frisch = new Bestand(); await frisch.InitializeAsync(); // eigener Bestand, damit die übrigen Tests ihre Zahlen behalten
        try
        {
            await frisch.Dienst.AlleSpeichernAsync(frisch.Admin, [.. z.Select(x => x.Satz).OfType<Datensatz>()]); var n = await frisch.Daten(); var e = n.Einheiten.Single(x => x.Kurz == "AU-1");
            Assert.Equal(["0.1.1", "AU-1-EG"], Raumeinheiten.Masse(n.Projekt, e).Raeume.Select(r => r.Nummer)); Assert.Equal("Prüfung", e.Ausstattungen.Single().Wartungen.Single().Beschreibung);
            Assert.Null(n.Raeume.Single(r => r.Nummer == "TH-01-OG1").RaumeinheitId);
        }
        finally { await frisch.DisposeAsync(); }

        // Eine ältere Vorlage kennt weder Blatt noch Spalten: Die Zuordnung bleibt
        Assert.Empty(Lesen(Mappe((blatt, sp) => { foreach (var n in new[] { "Raum", "Ausstattung", "Wartung" }) { var w = blatt(n); w.Column(sp(w, "Raumeinheit")).Delete(); } blatt("Raumeinheit").Delete(); })));
    }

    [Theory, InlineData("de"), InlineData("en"), InlineData("es"), InlineData("fr")]
    public async Task UnveraenderteVorlage_ErgibtKeineAenderungen(string sprache)
    {
        Sprache(sprache); var d = await b.Daten();
        var x = Excel.Vorlage(d, leer: false); Ablegen($"vorlage-{sprache}.xlsx", x);
        var z = Import.Lesen(new MemoryStream(x), d, Raumbuchdienst.Klon);
        Assert.True(z.Count > 150);
        Assert.Equal([], z.Where(i => i.Art != Importart.Unveraendert).Select(i => $"{i.Blatt} {i.Zeile} {i.Titel}: {string.Join("; ", i.Einzelheiten)}"));
    }

    [Fact]
    public async Task Vorlage_AusgefuelltUndUebernommen()
    {
        Sprache("de"); var d = await b.Daten(); var vorher = d.Raeume.Count;
        using var wb = new XLWorkbook(new MemoryStream(Excel.Vorlage(d, leer: false)));
        IXLWorksheet Blatt(string n) => wb.Worksheets.Single(w => w.Cell(1, 1).GetString() == "#" + n);
        int Sp(IXLWorksheet w, string n) => w.Row(1).CellsUsed().Single(c => c.GetString() == n).Address.ColumnNumber;
        var ra = Blatt("Raum"); var wa = Blatt("Wand"); var wt = Blatt("Wartung");
        var nr = d.Raeume[0].Nummer;
        var zeile = ra.Column(Sp(ra, "Nummer")).CellsUsed().Single(c => c.GetString() == nr).Address.RowNumber;
        ra.Cell(zeile, Sp(ra, "Bodenfarbe")).SetValue("=1+1"); ra.Cell(zeile, Sp(ra, "HoeheMm")).SetValue(2777); ra.Cell(zeile, Sp(ra, "TempSommer")).SetValue("25,5");
        var neu = ra.LastRowUsed()!.RowNumber() + 1;
        void R(int z, string s, XLCellValue w) => ra.Cell(z, Sp(ra, s)).SetValue(w);
        R(neu, "Gebaeude", "A"); R(neu, "Geschoss", "EG"); R(neu, "Nummer", "0.99"); R(neu, "Bezeichnung", "Neuer Raum"); R(neu, "Barrierefrei", "yes"); R(neu, "Nutzungsart", "Büro"); R(neu, "Flaechenart", "NUF2");
        var nw = wa.LastRowUsed()!.RowNumber() + 1;
        wa.Cell(nw, Sp(wa, "RaumNummer")).SetValue("0.99"); wa.Cell(nw, Sp(wa, "Nummer")).SetValue("N"); wa.Cell(nw, Sp(wa, "LaengeMm")).SetValue(4000);
        // Fehlerzeilen: Zahl falsch, Raum unbekannt, Raum doppelt
        wa.Cell(nw + 1, Sp(wa, "RaumNummer")).SetValue("7.77"); wa.Cell(nw + 1, Sp(wa, "Nummer")).SetValue("X");
        R(neu + 1, "Gebaeude", "A"); R(neu + 1, "Geschoss", "EG"); R(neu + 1, "Nummer", nr); R(neu + 1, "Bezeichnung", "Doppelt");
        R(neu + 2, "Gebaeude", "A"); R(neu + 2, "Geschoss", "EG"); R(neu + 2, "Nummer", "0.98"); R(neu + 2, "Bezeichnung", "Falsch"); R(neu + 2, "Flaeche", "viel");
        using var ms = new MemoryStream(); wb.SaveAs(ms); ms.Position = 0;

        var e = Import.Lesen(ms, d, Raumbuchdienst.Klon);
        Assert.Equal(1, e.Count(x => x.Art == Importart.Geaendert)); Assert.Equal(2, e.Count(x => x.Art == Importart.Neu)); Assert.Equal(3, e.Count(x => x.Art == Importart.Fehler));
        await b.Dienst.AlleSpeichernAsync(b.Admin, [.. e.Where(x => x.Satz is not null).Select(x => x.Satz!)]);
        var danach = await b.Daten();
        Assert.Equal(vorher + 1, danach.Raeume.Count);
        var r0 = danach.Raeume.Single(r => r.Nummer == nr);
        Assert.Equal(("=1+1", 2777, 25.5m), (r0.Bodenfarbe, r0.HoeheMm, r0.TempSommer));
        var n0 = danach.Raeume.Single(r => r.Nummer == "0.99");
        Assert.True(n0.Barrierefrei); Assert.Equal(4000, n0.Waende.Single().LaengeMm); Assert.Equal(Flaechenart.NUF2, n0.Flaechenart);
        // Dieselbe Datei erneut: veralteter Stand wird erkannt, nicht überschrieben
        ms.Position = 0;
        Assert.Contains(Import.Lesen(ms, danach, Raumbuchdienst.Klon), x => x.Art == Importart.Fehler && x.Einzelheiten.Contains(Texte.T("I_Geaendert")));
        // Formelschutz in CSV
        var csv = Encoding.UTF8.GetString(Textausgabe.Csv(danach, Liste.Von("Raum"), new() { Spalten = ["Nummer", "Bodenfarbe", "Flaeche"] }));
        Assert.Contains("'=1+1", csv);
        await b.Dienst.LoeschenAsync(b.Admin, typeof(Raum), n0.Id, n0.Version);
    }

    [Fact]
    public async Task Kosten_ExcelStimmtMitBerechnungUeberein_OhneRechtFehltAlles()
    {
        Sprache("de"); var d = await b.Daten(); var k = Kostenrechnung.Berechnen(d);
        Assert.True(k.Summe.Einzelkosten > 10000); Assert.NotEmpty(k.OhnePreis);
        var x = Excel.Auswertungen(d, Kostenrechnung.Auswertungen(d, true)); Ablegen("kosten-de.xlsx", x); Ablegen("lv-de.xlsx", Excel.Leistungsverzeichnis(d, Leistungsverzeichnis.Von(k, d.Werte)));
        using (var wb = new XLWorkbook(new MemoryStream(x)))
        {
            decimal Wert(string blatt, string zeile) => wb.Worksheets.Single(w => w.Name == blatt).RowsUsed().First(r => r.Cell(1).GetString() == zeile).Cell(2).GetValue<decimal>();
            Assert.Equal(k.Summe.Brutto, Math.Round(Wert(Texte.T("A_Kostenberechnung"), Texte.T("A_Brutto")), 2));
            var m = wb.Worksheets.Single(w => w.Name == Texte.T("A_Einzelmengen"));
            Assert.Equal(k.Summe.Einzelkosten, m.Column(10).CellsUsed().Where(c => c.DataType == XLDataType.Number).Sum(c => Math.Round(c.GetValue<decimal>(), 2)));
        }
        Assert.Contains("Einheitspreis", Textausgabe.Json(d) is var j ? Encoding.UTF8.GetString(j) : "");
        var ohne = await b.Daten(false);
        var json = Encoding.UTF8.GetString(Textausgabe.Json(ohne));
        foreach (var wort in new[] { "Einheitspreis", "Kostenkennwert", "Unvorhergesehenes", "Beispielpreis" }) Assert.DoesNotContain(wort, json);
        using var v = new XLWorkbook(new MemoryStream(Excel.Vorlage(ohne, false)));
        Assert.DoesNotContain(v.Worksheets, w => w.Cell(1, 1).GetString() == "#Preisposition");
    }

    [Fact]
    public async Task Preise_LassenSichMitExcelPflegen()
    {
        Sprache("de"); var d = await b.Daten();
        using var wb = new XLWorkbook(new MemoryStream(Excel.Vorlage(d, leer: false)));
        var p = wb.Worksheets.Single(w => w.Cell(1, 1).GetString() == "#Preisposition");
        int Sp(string n) => p.Row(1).CellsUsed().Single(c => c.GetString() == n).Address.ColumnNumber;
        var z = p.Column(Sp("Bezeichnung")).CellsUsed().First(c => c.GetString() == "Sockelleiste").Address.RowNumber; p.Cell(z, Sp("Einheitspreis")).SetValue(13.75);
        var neu = p.LastRowUsed()!.RowNumber() + 1;
        foreach (var (s, w) in new (string, XLCellValue)[] { ("Bauteilart", "Leuchte"), ("Bezeichnung", "Montage"), ("Kostengruppe", "445"), ("Einheit", "Stück"), ("Einheitspreis", 20) }) p.Cell(neu, Sp(s)).SetValue(w);
        foreach (var (s, w) in new (string, XLCellValue)[] { ("Bauteilart", "Leuchte"), ("Bezeichnung", "Falsch"), ("Kostengruppe", "445"), ("Einheit", "m²"), ("Einheitspreis", 20) }) p.Cell(neu + 1, Sp(s)).SetValue(w);
        using var ms = new MemoryStream(); wb.SaveAs(ms); ms.Position = 0;
        var e = Import.Lesen(ms, d, Raumbuchdienst.Klon).Where(x => x.Art != Importart.Unveraendert).ToList();
        Assert.Equal([Importart.Geaendert, Importart.Neu, Importart.Fehler], e.Select(x => x.Art));
        Assert.Equal(13.75m, ((Preisposition)e[0].Satz!).Einheitspreis); Assert.Equal(b.Projekt, ((Preisposition)e[1].Satz!).ProjektId);
    }

    [Fact]
    public async Task KeineExcelDatei_WirdAbgelehnt()
    {
        var d = await b.Daten();
        Assert.Throws<InvalidDataException>(() => Import.Lesen(new MemoryStream([1, 2, 3]), d, Raumbuchdienst.Klon));
        using var wb = new XLWorkbook(); wb.AddWorksheet("x"); using var ms = new MemoryStream(); wb.SaveAs(ms); ms.Position = 0;
        Assert.Throws<InvalidDataException>(() => Import.Lesen(ms, d, Raumbuchdienst.Klon));
    }

    [Theory, InlineData("de"), InlineData("en"), InlineData("es"), InlineData("fr")]
    public async Task AlleAusgabenEntstehen(string sprache)
    {
        Sprache(sprache); var d = await b.Daten();
        foreach (var l in Liste.Alle)
        {
            var a = new Listenauswahl();
            Assert.NotEmpty(Excel.Liste(d, l, a)); Assert.StartsWith("%PDF", Encoding.ASCII.GetString(Pdf.Liste(d, l, a), 0, 4)); Assert.NotEmpty(Textausgabe.Csv(d, l, a));
        }
        Ablegen($"raumblatt-{sprache}.pdf", Pdf.Raumblatt(d)); Ablegen($"massen-{sprache}.pdf", Pdf.Auswertungen(d, "Massen", Massenauszug.Von(d))); Ablegen($"sicherheit-{sprache}.pdf", Pdf.Sicherheit(d));
        Ablegen($"raumliste-{sprache}.pdf", Pdf.Liste(d, Liste.Von("Raum"), new()));
        Ablegen($"merkmale-{sprache}.xlsx", Excel.Merkmalliste(d)); Ablegen($"massen-{sprache}.xlsx", Excel.Auswertungen(d, Massenauszug.Von(d)));
        foreach (var leer in new[] { false, true }) Ablegen($"abnahme{(leer ? "-leer" : "")}-{sprache}.pdf", Pdf.Abnahme(d with { Raeume = [.. d.Raeume.Take(3)] }, null, leer));
        var bild = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");
        Ablegen($"maengel-{sprache}.pdf", Pdf.Maengel(d, new(), new[] { (1, bild), (1, bild), (1, bild), (2, new byte[] { 1, 2 }) }.ToLookup(x => x.Item1, x => x.Item2)));
        Ablegen($"kosten-{sprache}.pdf", Pdf.Auswertungen(d, Texte.T("U_Kosten"), Kostenrechnung.Auswertungen(d, false)));
        Ablegen($"bedarf-{sprache}.pdf", Pdf.Auswertungen(d, Texte.T("U_Bedarf"), Bedarfsrechnung.Auswertungen(d.Projekt)));
    }

    [Fact]
    public async Task Json_IstGueltigUndVollstaendig()
    {
        var d = await b.Daten();
        using var j = JsonDocument.Parse(Textausgabe.Json(d));
        Assert.Equal(d.Raeume.Count, j.RootElement.GetProperty("Gebaeude").EnumerateArray().Sum(g => g.GetProperty("Raeume").GetArrayLength()));
    }

    [Fact]
    public async Task Ifc_RundlaufMitGleichenMengenUndStabilenKennungen()
    {
        Sprache("de"); var d = await b.Daten();
        var inhalt = Ifc.Schreiben(d); Ablegen("musterhaus.ifc", inhalt);
        using var m = new MemoryModel(new EntityFactoryIfc4());
        Assert.Equal(0, m.LoadStep21(new MemoryStream(inhalt), inhalt.Length));
        var raeume = m.Instances.OfType<IIfcSpace>().ToList();
        Assert.Equal(d.Raeume.Count, raeume.Count);
        Assert.Equal(d.Projekt.Gebaeude.Sum(g => g.Geschosse.Count), m.Instances.OfType<IIfcBuildingStorey>().Count());
        Assert.Equal(d.Raeume.SelectMany(r => r.Waende).Sum(w => w.Fenster.Count), m.Instances.OfType<IIfcWindow>().Count());
        Assert.Equal(d.Tueren.Count(t => t.Seiten.Count > 0), m.Instances.OfType<IIfcDoor>().Count());
        foreach (var r in d.Raeume)
        {
            var s = raeume.Single(x => x.Name == r.Nummer);
            var q = s.IsDefinedBy.Select(x => x.RelatingPropertyDefinition).OfType<IIfcElementQuantity>().Single().Quantities;
            Assert.Equal((double)r.Flaeche!, (double)q.OfType<IIfcQuantityArea>().Single(x => x.Name == "NetFloorArea").AreaValue, 3);
            Assert.Equal((double)Berechnung.Volumen(r)!, (double)q.OfType<IIfcQuantityVolume>().Single().VolumeValue, 3);
            Assert.Single(s.Decomposes);
        }
        var ids = m.Instances.OfType<IIfcRoot>().Select(x => x.GlobalId.ToString()).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.All(ids, i => Assert.Equal(22, i!.Length));
        using var m2 = new MemoryModel(new EntityFactoryIfc4()); var zweit = Ifc.Schreiben(d); m2.LoadStep21(new MemoryStream(zweit), zweit.Length);
        Assert.Equal(ids.Order(), m2.Instances.OfType<IIfcRoot>().Select(x => x.GlobalId.ToString()).Order());
    }

    [Fact]
    public async Task Ifc_InhaltHaengtNichtAnDerSpracheUndNenntNurAngegebenes()
    {
        var d = await b.Daten();
        string Text(string sprache) { Sprache(sprache); var t = Encoding.UTF8.GetString(Ifc.Schreiben(d)); Assert.Equal(sprache, CultureInfo.CurrentUICulture.TwoLetterISOLanguageName); return t[t.IndexOf("DATA;", StringComparison.Ordinal)..]; }
        var de = Text("de"); Assert.Equal(de, Text("en"));
        d.Projekt.Austauschsprache = Austauschsprache.En;
        try { Assert.NotEqual(de, Text("de")); } finally { d.Projekt.Austauschsprache = Austauschsprache.De; }

        Sprache("de"); var inhalt = Ifc.Schreiben(d); using var m = new MemoryModel(new EntityFactoryIfc4()); m.LoadStep21(new MemoryStream(inhalt), inhalt.Length);
        Dictionary<string, IIfcPropertySingleValue> Satz(IIfcObject o, string name) => o.IsDefinedBy.Select(x => x.RelatingPropertyDefinition).OfType<IIfcPropertySet>().Where(s => s.Name == name).SelectMany(s => s.HasProperties).OfType<IIfcPropertySingleValue>().ToDictionary(e => e.Name.ToString());
        var raeume = m.Instances.OfType<IIfcSpace>().ToDictionary(x => x.Name.ToString()!);
        var buero = raeume["0.1.2"];
        Assert.False(Satz(buero, "HSRaumbuch_Elektro").ContainsKey("Wlan")); Assert.Equal(true, Satz(buero, "HSRaumbuch_Barriere")["Barrierefrei"].NominalValue.Value);
        Assert.Equal(false, Satz(raeume["U.1.1"], "Pset_SpaceCommon")["HandicapAccessible"].NominalValue.Value); // ausdrücklich „Nein“
        Assert.Equal("Lichte Höhe [mm]", Satz(buero, "HSRaumbuch_Stamm")["HoeheMm"].Description.ToString());
        Assert.Equal(8L, Satz(buero, "HSRaumbuch_Technik")["Steckdosen"].NominalValue.Value);
        var soll = Satz(buero, "HSRaumbuch_Soll"); Assert.Equal((15d, 2500L), (soll["MinFlaeche"].NominalValue.Value, soll["MinHoeheMm"].NominalValue.Value)); // Fläche aus dem Bedarf, nicht aus dem Raumtyp
        Assert.Equal(true, Satz(raeume["1.1.2"], "Pset_SpaceThermalRequirements")["AirConditioning"].NominalValue.Value); Assert.False(Satz(buero, "Pset_SpaceThermalRequirements").ContainsKey("AirConditioning"));
        Assert.Equal("Büro Standard", Assert.Single(buero.IsTypedBy).RelatingType.Name.ToString()); Assert.Empty(raeume["U.1.1"].IsTypedBy);
        Assert.Equal(d.Raeume.Sum(r => r.Ausstattungen.Sum(a => a.Anzahl)) + d.Einheiten.Sum(e => e.Ausstattungen.Sum(a => a.Anzahl)), m.Instances.OfType<IIfcFurnishingElement>().Count());
        Assert.DoesNotContain("Kosten", de); Assert.DoesNotContain("Mehrwertsteuer", de);

        var datei = Path.GetTempFileName(); // Ausstattung kommt beim Einlesen wieder an
        try { await File.WriteAllBytesAsync(datei, inhalt); Assert.Contains(IfcLesen.Raeume(datei, d.Werte), f => f.Nummer == "1.1.2" && f.Ausstattung.GetValueOrDefault("Laborabzug") == 1); } finally { File.Delete(datei); }
    }

    [Fact]
    public async Task Ifc_KlassifizierungUndKennzeichen()
    {
        var d = await b.Daten();
        MemoryModel Lesen() { var i = Ifc.Schreiben(d); Ablegen("klassifizierung.ifc", i); var x = new MemoryModel(new EntityFactoryIfc4()); x.LoadStep21(new MemoryStream(i), i.Length); return x; }
        using (var leer = Lesen()) Assert.Empty(leer.Instances.OfType<IIfcRelAssociatesClassification>());

        (d.Projekt.Klassifikationssystem, d.Projekt.Klassifikationsausgabe) = ("Beispielsystem", "2026");
        var g = d.Projekt.Gebaeude[0]; (g.Klasse, g.Kennzeichen) = ("G-1", "+A"); (g.Geschosse[0].Kennzeichen, g.Bereiche[0].Kennzeichen) = ("+A.1", "+A.N");
        var r = d.Raeume.Single(x => x.Nummer == "0.1.2"); (r.Klasse, r.Kennzeichen) = ("R-20", "+A.EG.2"); var r2 = d.Raeume.Single(x => x.Nummer == "0.1.3"); r2.Klasse = "R-20"; d.Projekt.Raumtypen[0].Klasse = "R-20";
        var a = d.Raeume.SelectMany(x => x.Ausstattungen).First(); a.Klasse = "E-5"; d.Tueren.First(t => t.Seiten.Count > 0).Klasse = "T-1"; d.Raeume.SelectMany(x => x.Waende).SelectMany(w => w.Fenster).First().Klasse = "F-1";
        using var m = Lesen();
        var system = Assert.Single(m.Instances.OfType<IIfcClassification>()); Assert.Equal(("Beispielsystem", "2026"), (system.Name.ToString(), system.Edition.ToString()));
        Assert.Single(m.Instances.OfType<IIfcRelAssociatesClassification>(), x => x.RelatingClassification == system && x.RelatedObjects.Single() is IIfcProject);
        var codes = m.Instances.OfType<IIfcRelAssociatesClassification>().Where(x => x.RelatingClassification is IIfcClassificationReference).ToDictionary(x => ((IIfcClassificationReference)x.RelatingClassification).Identification.ToString()!, x => x.RelatedObjects.ToList());
        Assert.Equal(["E-5", "F-1", "G-1", "R-20", "T-1"], codes.Keys.Order());
        Assert.All(m.Instances.OfType<IIfcClassificationReference>(), x => Assert.Same(system, x.ReferencedSource));
        Assert.Equal((2, 1, a.Anzahl), (codes["R-20"].OfType<IIfcSpace>().Count(), codes["R-20"].OfType<IIfcSpaceType>().Count(), codes["E-5"].OfType<IIfcFurnishingElement>().Count()));
        string? Kz(IIfcObject o) => o.IsDefinedBy.Select(x => x.RelatingPropertyDefinition).OfType<IIfcPropertySet>().Where(s => s.Name == "HSRaumbuch_Kennzeichen").SelectMany(s => s.HasProperties).OfType<IIfcPropertySingleValue>().FirstOrDefault(x => x.Name == "Kennzeichen")?.NominalValue?.ToString();
        Assert.Equal(["+A", "+A.1", "+A.EG.2", "+A.N"], m.Instances.OfType<IIfcObject>().Select(Kz).OfType<string>().Order(StringComparer.Ordinal));
        var ids = m.Instances.OfType<IIfcRoot>().Select(x => x.GlobalId.ToString()).ToList(); Assert.Equal(ids.Count, ids.Distinct().Count());
    }

    [Fact]
    public async Task Kennzeichen_DoppelteFallenInDerVorschauAuf()
    {
        Sprache("de"); var d = await b.Daten(); using var wb = new XLWorkbook(new MemoryStream(Excel.Vorlage(d, leer: false)));
        var ws = wb.Worksheets.Single(w => w.Cell(1, 1).GetString() == "#Raum"); int S(string n) => ws.Row(1).CellsUsed().Single(c => c.GetString() == n).Address.ColumnNumber;
        for (var i = 1; i <= 3; i++) { ws.Cell(Excel.Kopfzeile + i, S("Kennzeichen")).Value = i == 3 ? "K1" : "K" + i; ws.Cell(Excel.Kopfzeile + i, S("Klasse")).Value = "R-20"; }
        using var s = new MemoryStream(); wb.SaveAs(s); s.Position = 0;
        var l = Import.Lesen(s, d, Raumbuchdienst.Klon);
        Assert.Equal((2, 1), (l.Count(z => z.Art == Importart.Geaendert), l.Count(z => z.Art == Importart.Fehler))); Assert.Contains("Referenzkennzeichen", l.Single(z => z.Art == Importart.Fehler).Einzelheiten[0]);
    }

    [Fact]
    public async Task FilterUndSortierung_GeltenAuchNumerisch()
    {
        Sprache("de"); var d = await b.Daten(); var l = Liste.Von("Raum");
        var z = l.Zeilen(d, new() { Sortierung = "Flaeche", Absteigend = true });
        Assert.Equal(d.Raeume.Max(r => r.Flaeche), z[0].Raum!.Flaeche);
        Assert.All(l.Zeilen(d, new() { Filter = new() { ["Geschoss"] = "og" } }), x => Assert.Equal("OG1", x.Raum!.Geschoss!.Kurz));
    }
}

public class Vdi3805Tests
{
    /// <summary>Frei erfundener Datensatz „Musterwärme“.</summary>
    private const string Probe = """
        010;6;200204;Musterwärme GmbH;20260101;;;
        100;1;1;Flachheizkörper;;;;
        110;1;1;Modell Eins;;;;
        700;1;1;600;100;Typ 22;;M;
        710.01;1;400;
        710.01;2;1000;
        710.02;1;1500.5;1.3;;;;
        700;2;1;600;140;Glieder 4;;S;50;
        710.01;1;500;
        710.02;1;80;1.28;;;;
        700;3;1;1200;60;Bad;;A;
        710.01;1;600;
        710.02;1;890.24;1.28;;;;
        """;

    [Fact]
    public void LeistungWirdJeBaulaengeUmgerechnet()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var l = Vdi3805.Lesen(new MemoryStream(Encoding.GetEncoding(1252).GetBytes(Probe)));
        Assert.Equal([600.2m, 1500.5m, 800m, 890.2m], l.Select(x => x.Normwaerme!.Value));
        Assert.All(l, x => Assert.Equal("Musterwärme GmbH", x.Firma));
        Assert.Equal((600, 100, 400, "Typ 22"), (l[0].BauhoeheMm, l[0].BautiefeMm, l[0].BaulaengeMm, l[0].Typ));
    }

    [Fact] public void FremdeDatei_WirdAbgelehnt() => Assert.Throws<InvalidDataException>(() => Vdi3805.Lesen(new MemoryStream(Encoding.UTF8.GetBytes("Hallo\nWelt"))));
}
