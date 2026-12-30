using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using HubeSoft.Raumbuch.Ausgabe;
using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Tests;

/// <summary>Läuft nur, wenn HSRB_GAEB_XSD auf einen Ordner mit den Schemas von gaeb.de zeigt (auch in Unterordnern). Sie gehören nicht ins Repository.</summary>
public sealed class SchemaTheoryAttribute : TheoryAttribute
{
    public static string? Ordner => Environment.GetEnvironmentVariable("HSRB_GAEB_XSD") is { Length: > 0 } o ? o : null;
    public SchemaTheoryAttribute() { if (Ordner is null) Skip = "HSRB_GAEB_XSD ist nicht gesetzt."; }
}

public sealed class GaebTests(Bestand b) : IClassFixture<Bestand>
{
    private const string Schluessel = "0123456789abcdef0123456789abcdef";
    private static readonly Ausschreibung Kopf = new() { Name = "Ausbau <Süd> & Nord", Kennung = Schluessel, ZeitUtc = new(2026, 5, 4, 10, 0, 0, DateTimeKind.Utc) };
    private static void Sprache(string s) { CultureInfo.CurrentUICulture = new(s); CultureInfo.CurrentCulture = CultureInfo.CreateSpecificCulture(s); }
    private static byte[] Datei(Projekt p, IReadOnlyList<Leistungsgruppe> g, Gaebphase phase, string fassung) => Gaeb.Schreiben(p, Kopf, g, phase, fassung, "1.0");
    private static XElement Lesen(byte[] x) => XDocument.Load(new MemoryStream(x)).Root!;
    private static IEnumerable<string> Werte(XElement e, string name) => e.Descendants(e.Name.Namespace + name).Select(x => x.Value);

    private async Task<(Projektdaten D, List<Leistungsgruppe> G)> Beispiel() { var d = await b.Daten(); return (d, Leistungsverzeichnis.Von(Kostenrechnung.Berechnen(d), d.Werte)); }

    /// <summary>Wie ein Bieterprogramm: nur Aufbau, Ordnungszahlen und Preise, Schlüssel zurückgegeben.</summary>
    private static byte[] Angebot(byte[] x83, Func<int, string?> preis, string? kennung = Schluessel, string cur = "EUR", string mehr = "")
    {
        var q = Lesen(x83); var a = q.Name.Namespace; XNamespace z = a.NamespaceName.Replace("DA83", "DA84"); var i = 0;
        XElement E(string n, params object?[] w) => new(z + n, w);
        XElement Kopie(XElement e) => new(z + e.Name.LocalName, e.HasElements ? e.Elements().Select(Kopie) : e.Value);
        var info = q.Descendants(a + "BoQInfo").Single(); XElement Null() => E("Totals", E("Total", "0.00"));
        return Encoding.UTF8.GetBytes(E("GAEB", Kopie(q.Element(a + "GAEBInfo")!), E("PrjInfo", E("NamePrj", "x")), E("Award", E("DP", 84), E("AwardInfo", kennung is null ? null : E("BoQID", kennung), E("Cur", cur), E("BidDate", "2026-06-07")),
            E("CTR", E("Address", E("Name1", "Muster-Ausbau"), E("Street", "-"), E("PCode", "-"), E("City", "-"))),
            E("BoQ", new XAttribute("ID", "x"), E("BoQInfo", E("Name", "x"), info.Elements(a + "BoQBkdn").Select(Kopie), mehr.Length > 0 ? E("Totals", E("Total", "100.00"), E("DiscountPcnt", mehr), E("TotAfterDisc", "98.00")) : null),
                E("BoQBody", q.Descendants(a + "BoQCtgy").Select(c => E("BoQCtgy", c.Attributes(), E("BoQBody", E("Itemlist", c.Descendants(a + "Item").Select(p => { var w = preis(i++); return E("Item", p.Attributes(), w is null ? E("NotOffered", "Yes") : E("UP", w), w is null ? null : E("IT", "0.00")); }))), Null())))))).ToString());
    }

    public static TheoryData<string, string> Alle { get { var t = new TheoryData<string, string>(); foreach (var f in Gaeb.Fassungen) foreach (var s in Texte.Sprachen) t.Add(f, s); return t; } }

    [Theory, MemberData(nameof(Alle))]
    public async Task Rundlauf_AngebotFindetZurPosition(string fassung, string sprache)
    {
        Sprache(sprache); var (d, g) = await Beispiel(); var alle = g.SelectMany(x => x.Positionen).ToList(); Assert.True(alle.Count > 5);
        var x = Datei(d.Projekt, g, Gaebphase.Angebotsaufforderung, fassung);
        if (Environment.GetEnvironmentVariable("HSRB_AUSGABE") is { } o && sprache == "de") foreach (var ph in Enum.GetValues<Gaebphase>()) File.WriteAllBytes(Path.Combine(o, $"gaeb-{fassung}.x{(int)ph}"), Datei(d.Projekt, g, ph, fassung));
        var a = GaebLesen.Lesen(Angebot(x, i => i == 0 ? null : $"{1000 + i}.125"));
        Assert.Equal(("Muster-Ausbau", new DateOnly(2026, 6, 7), false, (bool?)true), (a.Bieter, a.Datum, a.Nachlass, Angebotsabgleich.Gehoert(a, Schluessel)));
        Assert.Equal(alle.Select(p => p.Oz), a.Positionen.Select(p => p.Oz)); Assert.Null(a.Positionen[0].Preis); Assert.Equal(1001.125m, a.Positionen[1].Preis);
        var z = Angebotsabgleich.Vergleichen(g, a, d.Projekt.Preise); Assert.Equal(alle.Count, z.Count); Assert.Equal(Angebotsart.NichtAngeboten, z[0].Art); Assert.Contains(z, q => q.Art == Angebotsart.Uebernehmbar);
        Assert.All(z, q => Assert.Equal(alle.Single(l => l.Oz == q.Oz).PreisId, q.Ziel!.Id));
    }

    [Fact]
    public async Task EigenePreise_StehenNurImKostenanschlag()
    {
        Sprache("de"); var (d, g) = await Beispiel();
        // Auffällige Preise, die sich in der Datei suchen lassen
        var n = 0; g = [.. g.Select(x => x with { Positionen = [.. x.Positionen.Select(p => p with { Preis = 98765 + n++ })] })];
        foreach (var phase in new[] { Gaebphase.Leistungsbeschreibung, Gaebphase.Angebotsaufforderung })
        {
            var x = Datei(d.Projekt, g, phase, "3.3"); var e = Lesen(x);
            foreach (var name in new[] { "UP", "IT", "Totals", "Total" }) Assert.Empty(Werte(e, name));
            Assert.DoesNotContain("9876", Encoding.UTF8.GetString(x));
            Assert.Equal(g.SelectMany(q => q.Positionen).Select(p => p.Menge), Werte(e, "Qty").Select(w => decimal.Parse(w, CultureInfo.InvariantCulture)));
        }
        var k = Lesen(Datei(d.Projekt, g, Gaebphase.Kostenanschlag, "3.3")); decimal D(string w) => decimal.Parse(w, CultureInfo.InvariantCulture);
        Assert.Equal(g.SelectMany(q => q.Positionen).Select(p => p.Preis), Werte(k, "UP").Select(D));
        var summen = Werte(k, "Total").Select(D).ToList(); Assert.Equal(summen[0], summen.Skip(1).Sum()); Assert.Equal(summen[0], Werte(k, "IT").Sum(D));
    }

    [Fact]
    public void Texte_LangtextErsatzSonderzeichenUndKuerzung()
    {
        var p = new Projekt { Name = new string('x', 58) + "😀😀" };
        var e = Lesen(Datei(p, [new("a", "Titel", [new("01.0010", "Kurz\u0001", null, 1.5m, Einheit.M2, 1, 1), new("01.0020", "K", "Zeile 1\r\n<b>\tZeile 2", 2, Einheit.Stueck, 2, 1), new("01.0030", "K", "", 2, Einheit.M, 3, 1)])], Gaebphase.Angebotsaufforderung, "3.4"));
        Assert.Equal(["Kurz", "Zeile 1<b> Zeile 2", "K"], Werte(e, "DetailTxt")); Assert.Equal(["m2", "St", "m"], Werte(e, "QU")); Assert.Equal("1.500", Werte(e, "Qty").First());
        Assert.Equal(new string('x', 58) + "😀", Werte(e, "NamePrj").Single()); Assert.Equal(20, Werte(e, "Name").Single().Length);
    }

    [Fact]
    public async Task Angebot_HinweiseUndAbgelehnteDateien()
    {
        Sprache("de"); var (d, g) = await Beispiel(); var x83 = Datei(d.Projekt, g, Gaebphase.Angebotsaufforderung, "3.3");
        Assert.True(GaebLesen.Lesen(Angebot(x83, _ => "1", mehr: "2")).Nachlass); Assert.Null(Angebotsabgleich.Gehoert(GaebLesen.Lesen(Angebot(x83, _ => "1", null)), Schluessel)); Assert.False(Angebotsabgleich.Gehoert(GaebLesen.Lesen(Angebot(x83, _ => "1", "fremd")), Schluessel));
        void Fehler(string schluessel, byte[] x) => Assert.Equal(schluessel, Assert.Throws<InvalidDataException>(() => GaebLesen.Lesen(x)).Message);
        byte[] T(string t) => Encoding.UTF8.GetBytes(t); var gut = Encoding.UTF8.GetString(Angebot(x83, _ => "1"));
        Fehler("I_GaebPhase", x83); Fehler("I_GaebAlt", T("00        84L  1122PPPP")); Fehler("I_GaebAlt", T("#begin[GAEB]")); Fehler("I_GaebWaehrung", Angebot(x83, _ => "1", cur: "CHF"));
        Fehler("I_GaebFassung", T(gut.Replace("DA84/3.3", "DA84/3.1"))); Fehler("I_GaebUngueltig", T("<html/>")); Fehler("I_GaebUngueltig", []); Fehler("I_GaebUngueltig", T(gut[..^20])); Fehler("I_GaebUngueltig", Angebot(x83, _ => "1,50"));
        Fehler("I_GaebUngueltig", T("<!DOCTYPE GAEB [<!ENTITY a SYSTEM \"file:///c:/windows/win.ini\">]>" + gut));
        // Kodierungen, die andere Programme schreiben
        Assert.NotEmpty(GaebLesen.Lesen([.. Encoding.UTF8.Preamble, .. T(gut)]).Positionen); Assert.NotEmpty(GaebLesen.Lesen([.. Encoding.Unicode.Preamble, .. Encoding.Unicode.GetBytes(gut)]).Positionen);
        Assert.Equal("Müster-Ausbau", GaebLesen.Lesen(CodePagesEncodingProvider.Instance.GetEncoding(1252)!.GetBytes("<?xml version=\"1.0\" encoding=\"windows-1252\"?>" + gut.Replace("Muster-Ausbau", "Müster-Ausbau"))).Bieter);
    }

    [SchemaTheory, InlineData("3.3"), InlineData("3.4")]
    public async Task Dateien_EntsprechenDemSchemaDesGaeb(string fassung)
    {
        Sprache("de"); var (d, g) = await Beispiel(); var x83 = Datei(d.Projekt, g, Gaebphase.Angebotsaufforderung, fassung);
        List<(int, byte[])> dateien = [.. Enum.GetValues<Gaebphase>().Select(p => ((int)p, Datei(d.Projekt, g, p, fassung))), (84, Angebot(x83, i => i == 0 ? null : "1.125", mehr: "2"))]; // das selbst gebaute Angebot soll ein echtes abbilden
        foreach (var (phase, x) in dateien)
        {
            var xsd = Assert.Single(Directory.GetFiles(SchemaTheoryAttribute.Ordner!, $"GAEB_DA_XML_{phase}_{fassung}_*.xsd", SearchOption.AllDirectories));
            var schema = new XmlSchemaSet { XmlResolver = new XmlUrlResolver() }; schema.Add(null, xsd); var fehler = new List<string>();
            XDocument.Load(new MemoryStream(x)).Validate(schema, (_, e) => fehler.Add($"X{phase}: {e.Message}")); Assert.Equal([], fehler.Distinct().Take(5));
        }
    }

    /// <summary>Fremd erzeugte Angebote (Prüfdatei des BVBS): drei Ebenen, Index und Zuschlagspositionen.</summary>
    [SchemaTheory, InlineData("*.x84")]
    public void Pruefdatei_WirdGelesen(string muster) => Assert.All(Directory.GetFiles(SchemaTheoryAttribute.Ordner!, muster, SearchOption.AllDirectories), datei =>
    {
        var a = GaebLesen.Lesen(File.ReadAllBytes(datei)); Assert.Equal(a.Positionen.Count, a.Positionen.Select(p => p.Oz).Distinct().Count());
        Assert.Equal(5000m, a.Positionen.Single(p => p.Oz == "001.001.0010").Preis); Assert.Equal(500m, a.Positionen.Single(p => p.Oz == "001.001.0010.1").Preis); Assert.Equal(66m, a.Positionen[^1].Preis);
    });
}
