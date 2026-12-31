using System.Globalization;
using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using HubeSoft.Raumbuch.Ausgabe;
using HubeSoft.Raumbuch.Daten;
using HubeSoft.Raumbuch.Fachlogik;
using Xbim.Ifc4.Interfaces;
using Xbim.IO.Memory;

namespace HubeSoft.Raumbuch.Tests;

/// <summary>Eigene Merkmale in Listen, Vorlage und Ausgaben. Das Beispielprojekt legt drei fest: Nutzlast, Sprachalarmierung, Reinigungsrevier.</summary>
public sealed class EigenmerkmaleTests(Bestand b) : IClassFixture<Bestand>
{
    private static void Sprache(string s) { CultureInfo.CurrentUICulture = new(s); CultureInfo.CurrentCulture = CultureInfo.CreateSpecificCulture(s); }

    [Fact]
    public async Task Vorlage_LiestUndSchreibtEigeneMerkmale()
    {
        Sprache("de"); var d = await b.Daten(); using var wb = new XLWorkbook(new MemoryStream(Excel.Vorlage(d, leer: false)));
        var ws = wb.Worksheets.Single(w => w.Cell(1, 1).GetString() == "#Raum"); int Sp(string n) => ws.Row(1).CellsUsed().Single(c => c.GetString() == n).Address.ColumnNumber;
        IXLRow Zeile(string nr) => ws.RowsUsed().Single(z => z.RowNumber() > 2 && z.Cell(Sp("Nummer")).GetString() == nr);
        Assert.Equal("Nutzlast [kN/m²]", ws.Cell(2, Sp("M_Nutzlast")).GetString()); Assert.Equal(3.5, Zeile("1.1.2").Cell(Sp("M_Nutzlast")).GetDouble()); Assert.Equal("ja", Zeile("1.1.2").Cell(Sp("M_Sprachalarmierung")).GetString());
        Zeile("1.1.2").Cell(Sp("M_Nutzlast")).SetValue(5.25); Zeile("1.1.2").Cell(Sp("M_Sprachalarmierung")).SetValue("Nein"); Zeile("0.1.2").Cell(Sp("M_Nutzlast")).Clear(); Zeile("0.1.3").Cell(Sp("M_Reinigungsrevier")).SetValue("Ost");
        using var s = new MemoryStream(); wb.SaveAs(s); s.Position = 0; var l = Import.Lesen(s, d, Raumbuchdienst.Klon).Where(z => z.Art != Importart.Unveraendert).ToList();
        Assert.Equal(["Nutzlast: 2,5 → –", "Reinigungsrevier: „Ost“ – Der Wert ist hier nicht zulässig.", "Nutzlast: 3,5 → 5,25", "Sprachalarmierung: ja → nein"], l.SelectMany(z => z.Einzelheiten));
        // Ältere Vorlagen ohne diese Spalten ändern nichts
        foreach (var n in new[] { "M_Nutzlast", "M_Sprachalarmierung", "M_Reinigungsrevier" }) ws.Cell(1, Sp(n)).Clear();
        using var alt = new MemoryStream(); wb.SaveAs(alt); alt.Position = 0; Assert.All(Import.Lesen(alt, d, Raumbuchdienst.Klon), z => Assert.Equal(Importart.Unveraendert, z.Art));
    }

    [Fact]
    public async Task ListeJsonUndRaumblaetter_EnthaltenEigeneMerkmale()
    {
        Sprache("de"); var d = await b.Daten(kosten: false); var l = Liste.Von("Raum");
        var csv = Encoding.UTF8.GetString(Textausgabe.Csv(d, l, new() { Spalten = ["Nummer", "M_Nutzlast"], Filter = new() { ["M_Reinigungsrevier"] = "Nord" }, Sortierung = "M_Nutzlast", Absteigend = true }));
        Assert.Contains("Nutzlast [kN/m²]\r\n1.1.2;3,5\r\n0.1.2;2,5\r\n", csv); Assert.DoesNotContain("U.1.1;", csv); // Filter wirkt
        var json = JsonDocument.Parse(Textausgabe.Json(d)).RootElement; Assert.Equal(3, json.GetProperty("Merkmaldefinitionen").GetArrayLength());
        var labor = json.GetProperty("Gebaeude")[0].GetProperty("Raeume").EnumerateArray().Single(r => r.GetProperty("Nummer").GetString() == "1.1.2").GetProperty("Merkmale");
        Assert.Equal((3.5m, true), (labor.GetProperty("Nutzlast").GetDecimal(), labor.GetProperty("Sprachalarmierung").GetBoolean()));
        Assert.Contains(Merkmale.Von(d), m => m is { Abschnitt: "Eigene Merkmale", Name: "Nutzlast", Wert: 3.5m, Einheit: "kN/m²", Raum.Nummer: "1.1.2" });
        Assert.NotEmpty(Pdf.Raumblatt(d)); Assert.NotEmpty(Word.Raumblatt(d));
    }

    private static MemoryModel Gelesen(byte[] t) => MemoryModel.OpenReadStep21(new MemoryStream(t));
    private static string Satz(IIfcSpace r, string name) => string.Join(" ", r.IsDefinedBy.Select(x => x.RelatingPropertyDefinition).OfType<IIfcPropertySet>().Where(s => s.Name == name).Select(s => string.Join(";", s.HasProperties.OfType<IIfcPropertySingleValue>().Select(p => $"{p.Name}={p.NominalValue}"))));

    [Fact]
    public async Task Ifc_SchreibtFreiBenanntenSatzUndSoll()
    {
        Sprache("de"); var d = await b.Daten(); using var aus = new MemoryStream(Ifc.Schreiben(d)); using var m = Gelesen(aus.ToArray());
        var labor = m.Instances.OfType<IIfcSpace>().Single(s => s.Name == "1.1.2");
        Assert.Equal("Nutzlast=3.5", Satz(labor, "AIA_Raum")); Assert.Equal("Sprachalarmierung=true;Reinigungsrevier=Nord", Satz(labor, "HSRaumbuch_Merkmale"), ignoreCase: true);
        Assert.Contains("M_Nutzlast=5", Satz(labor, "HSRaumbuch_Soll")); Assert.Contains("M_Sprachalarmierung=true", Satz(labor, "HSRaumbuch_Soll"), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Ein Satz gleichen Namens aus dem CAD-Programm bleibt; die eigenen Werte weichen aus, weil IFC je Raum nur einen Satz je Namen erlaubt.</summary>
    [Theory, InlineData(false), InlineData(true)]
    public async Task Rueckweg_ErsetztEigeneUndSchontFremdeSaetze(bool fremd)
    {
        Sprache("de"); var d = await b.Daten(); d.Raeume.Single(r => r.Nummer == "1.1.2").IfcId = "3AkHZJeMr1Ofr9PYF9lqN8";
        var modell = $"""
            ISO-10303-21;
            HEADER;
            FILE_DESCRIPTION((''),'2;1');
            FILE_NAME('','2026-01-01T00:00:00',(''),(''),'','','');
            FILE_SCHEMA(('IFC4'));
            ENDSEC;
            DATA;
            #1=IFCSPACE('3AkHZJeMr1Ofr9PYF9lqN8',$,'1',$,$,$,$,$,.ELEMENT.,.INTERNAL.,$);
            {(fremd ? "#2=IFCPROPERTYSINGLEVALUE('Nutzlast',$,IFCREAL(9.),$);\n#3=IFCPROPERTYSET('0V6JQWh0P1KOYkFv$0Ti9C',$,'AIA_Raum',$,(#2));\n#4=IFCRELDEFINESBYPROPERTIES('0V6JQWh0P1KOYkFv$0Ti9D',$,$,$,(#1),#3);" : "")}
            ENDSEC;
            END-ISO-10303-21;

            """;
        async Task<byte[]> Lauf(byte[] ein) { using var z = new MemoryStream(); await IfcAnreichern.Vorbereiten(() => new MemoryStream(ein), d)(z, default); return z.ToArray(); }
        var eins = await Lauf(Encoding.Latin1.GetBytes(modell)); var zwei = await Lauf(eins);
        foreach (var x in new[] { eins, zwei })
        {
            using var m = Gelesen(x); var r = m.Instances.OfType<IIfcSpace>().Single();
            Assert.Equal(fremd ? "Nutzlast=9" : "Nutzlast=3.5", Satz(r, "AIA_Raum"));
            Assert.Equal((fremd ? "AIA_Raum.Nutzlast=3.5;" : "") + "Sprachalarmierung=true;Reinigungsrevier=Nord", Satz(r, "HSRaumbuch_Merkmale"), ignoreCase: true);
        }
    }
}
