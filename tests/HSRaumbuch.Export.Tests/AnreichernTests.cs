using System.Globalization;
using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using HubeSoft.Raumbuch.Ausgabe;
using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;
using Xbim.Ifc4.Interfaces;
using Xbim.IO.Memory;

namespace HubeSoft.Raumbuch.Tests;

/// <summary>Rückweg der Raumdaten in ein vorhandenes Gebäudemodell.</summary>
public sealed class AnreichernTests(Bestand b) : IClassFixture<Bestand>
{
    private const string Eins = "3AkHZJeMr1Ofr9PYF9lqN8", Zwei = "3AkHZJeMr1Ofr9PYF9lqN9", Fremd = "3AkHZJeMr1Ofr9PYF9lqNA";
    private static void Sprache(string s) { CultureInfo.CurrentUICulture = new(s); CultureInfo.CurrentCulture = CultureInfo.CreateSpecificCulture(s); }

    /// <summary>Drei Räume; dazu alles, was beim Umschreiben verloren gehen könnte: genaue Zahlen, unbekannte Bauteile, Kommentare, ungewöhnliche Schreibweisen.</summary>
    private static string Modell(string schema, string mehr = "") => $"""
        ISO-10303-21;
        HEADER;
        FILE_DESCRIPTION(('ViewDefinition [CoordinationView]'),'2;1');
        FILE_NAME('Fremd; DATA;.ifc','2026-01-01T00:00:00',('B\X2\00FC\X0\ro'),('X'),'CAD 1','CAD 2','');
        FILE_SCHEMA(('{schema}'));
        ENDSEC;
        DATA;
        /* Kommentar; mit #900=IFCSPACE('x') und ' Hochkomma */
        #1=IFCPERSON($,'Muster',$,$,$,$,$,$);
        #2=IFCORGANIZATION($,'B\X2\00FC\X0\ro',$,$,$);
        #3=IFCPERSONANDORGANIZATION(#1,#2,$);
        #4=IFCAPPLICATION(#2,'1','CAD','CAD');
        #5=IFCOWNERHISTORY(#3,#4,$,.ADDED.,$,$,$,1700000000);
        #6=IFCSIUNIT(*,.LENGTHUNIT.,.MILLI.,.METRE.);
        #7=IFCUNITASSIGNMENT((#6));
        #8=IFCCARTESIANPOINT((0.,1.50000000000001E-05,1234567.89012345678));
        #9=IFCAXIS2PLACEMENT3D(#8,$,$);
        #10=IFCGEOMETRICREPRESENTATIONCONTEXT($,'Model',3,1.E-05,#9,$);
        #11=IFCPROJECT('0YvctVUKr0kugbFTf53O9L',#5,'P',$,$,$,$,(#10),#7);
        #12=IFCLOCALPLACEMENT($,#9);
        #13 = IFCSPACE('{Eins}',#5,'O''Neill; #99',$,$,#12,$,'Gr\X\F6\S\_e',.ELEMENT.,.INTERNAL.,$);
        #14=IFCSPACE('{Zwei}',#5,'2',$,$,
          #12,$,$,.ELEMENT.,.INTERNAL.,$); #15=IFCSPACE('{Fremd}',#5,'X-3',$,$,#12,$,'B\X2\00FC\X0\ro \S\d',.ELEMENT.,.INTERNAL.,$);
        #16=IFCWALLUNBEKANNT('abc',$);
        #17=IFCPROPERTYSINGLEVALUE('Eigen',$,IFCREAL(1.50),$);
        #18=IFCPROPERTYSET('0V6JQWh0P1KOYkFv$0Ti9C',#5,'Pset_SpaceCommon',$,(#17));
        #19=IFCRELDEFINESBYPROPERTIES('0V6JQWh0P1KOYkFv$0Ti9D',#5,$,$,(#13,#15),#18);
        {mehr}
        ENDSEC;
        END-ISO-10303-21;

        """;

    private async Task<Projektdaten> Daten()
    {
        var d = await b.Daten(kosten: false); (d.Raeume[0].IfcId, d.Raeume[1].IfcId) = (Eins, Zwei);
        d.Raeume[0].Bezeichnung = "Büro „Süd“ 'A' \\ 😀\nZeile 2"; return d;
    }
    private static async Task<string> Angereichert(string modell, Projektdaten d)
    {
        using var ziel = new MemoryStream(); await IfcAnreichern.Vorbereiten(() => new MemoryStream(Encoding.Latin1.GetBytes(modell)), d)(ziel, default); return Encoding.Latin1.GetString(ziel.ToArray());
    }
    private static MemoryModel Gelesen(string t) => MemoryModel.OpenReadStep21(new MemoryStream(Encoding.Latin1.GetBytes(t)));
    private static List<IIfcPropertySet> Saetze(MemoryModel m, string raum) => [.. m.Instances.OfType<IIfcSpace>().Single(s => s.GlobalId.ToString() == raum).IsDefinedBy.Select(r => r.RelatingPropertyDefinition).OfType<IIfcPropertySet>()];

    [Theory, InlineData("IFC2X3"), InlineData("IFC4")]
    public async Task KennzeichenUndKlasse_StehenAlsMerkmaleOhneKlassifikationsverweis(string schema)
    {
        Sprache("de"); var d = await Daten(); (d.Raeume[0].Kennzeichen, d.Raeume[0].Klasse) = ("+A.EG.0.1.2", "90.11");
        var nachher = await Angereichert(Modell(schema), d); using var m = Gelesen(nachher);
        var satz = Assert.Single(Saetze(m, Eins), s => s.Name == "HSRaumbuch_Kennzeichen");
        Assert.Equal(["+A.EG.0.1.2", "90.11"], satz.HasProperties.OfType<IIfcPropertySingleValue>().Select(x => x.NominalValue!.ToString()));
        Assert.DoesNotContain("CLASSIFICATION", nachher);
    }

    [Theory, InlineData("IFC2X3"), InlineData("IFC4"), InlineData("IFC4X3_ADD2")]
    public async Task Raumdaten_KommenHinzuDerRestBleibtBytegleich(string schema)
    {
        Sprache("de"); var d = await Daten(); var vorher = Modell(schema); var nachher = await Angereichert(vorher, d);
        // Der neue Teil ist ein zusammenhängendes Stück vor dem Ende der Daten
        var stelle = vorher.LastIndexOf("ENDSEC;", StringComparison.Ordinal); while (char.IsWhiteSpace(vorher[stelle - 1])) stelle--;
        Assert.Equal(vorher[..stelle], nachher[..stelle]); Assert.EndsWith(vorher[stelle..], nachher);
        Assert.All(nachher[stelle..^(vorher.Length - stelle)], z => Assert.InRange(z, '\n', '~'));

        using var m = Gelesen(nachher); var saetze = Saetze(m, Eins); var r = d.Raeume[0];
        Assert.Equal(IfcMerkmale.Raum(d, r).Select(s => s.Name).Append("Pset_SpaceCommon").Order(), saetze.Select(s => s.Name.ToString()).Order());
        var alle = saetze.SelectMany(s => s.HasProperties.OfType<IIfcPropertySingleValue>()).ToLookup(p => p.Name.ToString()!);
        Assert.Equal(r.Bezeichnung, alle["Bezeichnung"].First().NominalValue.ToString());
        Assert.Equal((double)r.Flaeche!.Value, Convert.ToDouble(alle["Flaeche"].First().NominalValue.Value, CultureInfo.InvariantCulture), 6);
        Assert.Equal("Netto-Raumfläche [m²]", alle["Flaeche"].First().Description.ToString());
        Assert.Equal("Pset_SpaceCommon", Assert.Single(Saetze(m, Fremd)).Name.ToString());
        var kennungen = m.Instances.OfType<IIfcRoot>().Select(x => x.GlobalId.ToString()).ToList(); Assert.Equal(kennungen.Count, kennungen.Distinct().Count());
        // In IFC 2x3 ist der Besitzer Pflicht
        Assert.All(m.Instances.OfType<IIfcRelDefinesByProperties>(), x => Assert.NotNull(x.OwnerHistory));
    }

    [Theory, InlineData("IFC2X3"), InlineData("IFC4")]
    public async Task Zweimal_ErsetztNurEigeneSaetze(string schema)
    {
        Sprache("de"); var d = await Daten(); var einmal = await Angereichert(Modell(schema), d); d.Raeume[0].Bezeichnung = "Neu benannt";
        var zweimal = await Angereichert(einmal, d); using var m = Gelesen(zweimal);
        Assert.Equal(IfcMerkmale.Raum(d, d.Raeume[0]).Count() + 1, Saetze(m, Eins).Count);
        Assert.Contains("Neu benannt", zweimal); Assert.DoesNotContain("Zeile 2", zweimal);
        using (var alt = Gelesen(einmal)) Assert.Equal(alt.Instances.Count, m.Instances.Count); // nichts bleibt verwaist liegen
        // Ein aus dem Raumbuch entfernter Raum behält, was er hat
        var ohne = d with { Raeume = [.. d.Raeume.Skip(1)] }; using var n = Gelesen(await Angereichert(zweimal, ohne)); Assert.Equal(Saetze(m, Eins).Count, Saetze(n, Eins).Count);
    }

    [Fact]
    public async Task EigeneSaetze_AnAnderenBauteilenBleiben()
    {
        Sprache("de"); var d = await Daten(); var kennung = Kennungen.Von(IfcMerkmale.Raum(d, d.Raeume[0]).First().Art, d.Raeume[0].Id);
        // Satz #21 gilt für Raum 1 und den fremden Raum, #24 nur für Raum 1, teilt sich aber ein Merkmal mit dem fremden Satz #27
        using var m = Gelesen(await Angereichert(Modell("IFC4", $"#22=IFCRELDEFINESBYPROPERTIES('0V6JQWh0P1KOYkFv$0Ti9E',#5,$,$,(#13,#15),#21);\n#20=IFCPROPERTYSINGLEVALUE('Alt',$,IFCLABEL('alt'),$);\n#21=IFCPROPERTYSET('{kennung}',#5,'HSRaumbuch_Allgemein',$,(#20));\n"
            + "#23=IFCPROPERTYSINGLEVALUE('Geteilt',$,IFCLABEL('g'),$);\n#24=IFCPROPERTYSET('0V6JQWh0P1KOYkFv$0Ti9F',#5,'HSRaumbuch_Weg',$,(#23));\n#25=IFCRELDEFINESBYPROPERTIES('0V6JQWh0P1KOYkFv$0Ti9G',#5,$,$,(#13),#24);\n#27=IFCPROPERTYSET('0V6JQWh0P1KOYkFv$0Ti9H',#5,'Fremder Satz',$,(#23));"), d));
        Assert.Contains(Saetze(m, Fremd), s => s.EntityLabel == 21); Assert.DoesNotContain(Saetze(m, Eins), s => s.EntityLabel is 21 or 24);
        Assert.Null(m.Instances[24]); Assert.Null(m.Instances[25]); Assert.NotNull(m.Instances[23]); Assert.NotNull(m.Instances[27]);
        var k = m.Instances.OfType<IIfcRoot>().Select(x => x.GlobalId.ToString()).ToList(); Assert.Equal(k.Count, k.Distinct().Count());
    }

    [Fact]
    public async Task Ausgabe_FolgtDerAustauschspracheUndEnthaeltKeinePreise()
    {
        Sprache("de"); var d = await Daten(); var deutsch = await Angereichert(Modell("IFC4"), d); Sprache("en"); Assert.Equal(deutsch, await Angereichert(Modell("IFC4"), d));
        foreach (var a in d.Raeume[0].Ausstattungen) foreach (var w in a.Wartungen) w.Kosten = 98765.43m;
        Assert.DoesNotContain("98765", await Angereichert(Modell("IFC4"), d)); Assert.DoesNotContain("Kosten", deutsch);
        d.Projekt.Austauschsprache = Austauschsprache.En; Assert.NotEqual(deutsch, await Angereichert(Modell("IFC4"), d));
    }

    [Fact]
    public async Task Abgleich_NenntRaeumeNurEinerSeite()
    {
        Sprache("de"); var d = await Daten(); var a = IfcAnreichern.Abgleichen(new MemoryStream(Encoding.Latin1.GetBytes(Modell("IFC4"))), d.Raeume);
        Assert.Equal([d.Raeume[0].Id, d.Raeume[1].Id], a.Verknuepft.Select(r => r.Id).Order()); Assert.Equal(["X-3 Büro ä"], a.NurImModell); Assert.Equal(d.Raeume.Count - 2, a.NurImRaumbuch.Count);
    }

    [Theory, InlineData("IFC2X2_FINAL", true, "I_IfcSchema"), InlineData("IFC4", false, "I_IfcUngueltig")]
    public async Task Ungeeignet_WirdVorDerAusgabeGemeldet(string schema, bool ganz, string text)
    {
        var d = await Daten(); var t = Modell(schema); if (!ganz) t = t[..t.LastIndexOf("ENDSEC", StringComparison.Ordinal)];
        Assert.Equal(text, Assert.Throws<InvalidDataException>(() => { IfcAnreichern.Vorbereiten(() => new MemoryStream(Encoding.Latin1.GetBytes(t)), d); }).Message);
    }

    [Fact]
    public async Task EigeneAusgabe_LaesstSichAnreichern()
    {
        // Räume ohne Kennung aus einem Modell tragen in der eigenen IFC-Ausgabe eine berechnete
        Sprache("de"); var d = await b.Daten(); var vorher = Encoding.Latin1.GetString(Ifc.Schreiben(d)); using var alt = Gelesen(vorher); using var neu = Gelesen(await Angereichert(vorher, d));
        Assert.Equal(alt.Instances.OfType<IIfcPropertySet>().Select(s => $"{s.GlobalId}{s.Name}").Order(), neu.Instances.OfType<IIfcPropertySet>().Select(s => $"{s.GlobalId}{s.Name}").Order());
    }

    /// <summary>Liefert wenige Bytes je Zugriff, wie ein Entpacker es darf.</summary>
    private sealed class Haeppchen(byte[] d) : MemoryStream(d) { public override int Read(byte[] p, int ab, int n) => base.Read(p, ab, Math.Min(n, 7)); }

    [Fact]
    public void StepText_ZerlegtVerlustfreiUndKenntSchreibweisen()
    {
        var t = Modell("IFC4") + "#99=X('" + new string('a', 300000) + "');/*;*/\r\n"; var z = new StringBuilder(); var n = 0;
        foreach (var a in StepText.Anweisungen(new Haeppchen(Encoding.Latin1.GetBytes(t)))) { z.Append(Encoding.Latin1.GetString(a.Span)); n++; }
        Assert.Equal(t, z.ToString()); Assert.Equal(6 + 1 + 19 + 2 + 1 + 1, n);
        foreach (var x in new[] { "", "a'b", @"C:\X2\", "Büro 😀", "ä", "Zeile\r\nzwei" }) Assert.Equal(x, StepText.Lesen(StepText.Schreiben(x)));
        Assert.Equal("ö–😀ß", StepText.Lesen(@"'\X\F6\X2\2013\X0\\X4\0001F600\X0\\S\_'")); Assert.Null(StepText.Lesen("$"));
    }

    [Fact]
    public async Task GlobalId_StehtInListenUndJsonAberNichtInDerVorlage()
    {
        Sprache("de"); var d = await Daten(); var l = Liste.Von("Raum"); var a = new Listenauswahl { Spalten = ["Nummer", Liste.GlobalId] };
        var csv = Encoding.UTF8.GetString(Textausgabe.Csv(d, l, a)); Assert.Contains("GlobalId (IFC)", csv); Assert.Contains(Eins, csv); Assert.Contains(Kennungen.Von("Raum", d.Raeume[2].Id), csv);
        using var j = JsonDocument.Parse(Textausgabe.Json(d)); var raeume = j.RootElement.GetProperty("Gebaeude").EnumerateArray().SelectMany(g => g.GetProperty("Raeume").EnumerateArray()).ToDictionary(r => r.GetProperty("Id").GetInt32(), r => r.GetProperty("GlobalId").GetString()!);
        Assert.Equal(d.Raumkennungen.OrderBy(x => x.Key), raeume.OrderBy(x => x.Key));
        using var wb = new XLWorkbook(new MemoryStream(Excel.Vorlage(d, leer: false))); Assert.DoesNotContain(wb.Worksheets.SelectMany(w => w.CellsUsed()), c => c.GetString().Contains("GlobalId") || c.GetString() == Eins);
        // Eine Auswahl der Räume darf keine alten Kennungen behalten
        Assert.Equal([d.Raeume[2].Id], (d with { Raeume = [d.Raeume[2]] }).Raumkennungen.Keys);
        for (var i = 0; i < 50; i++) { var g = Guid.NewGuid(); Assert.Equal(Xbim.Ifc4.UtilityResource.IfcGloballyUniqueId.ConvertToBase64(g), Kennungen.Kurz(g)); }
    }
}
