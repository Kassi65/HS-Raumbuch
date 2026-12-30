using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using HubeSoft.Raumbuch.Ausgabe;
using HubeSoft.Raumbuch.Daten;
using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Tests;

/// <summary>Raumübernahme aus fremden Listen, Plänen und Modellen sowie die Word-Ausgabe.</summary>
public sealed class UebernahmeTests(Bestand b) : IClassFixture<Bestand>
{
    private static void Sprache(string s) { CultureInfo.CurrentUICulture = new(s); CultureInfo.CurrentCulture = CultureInfo.CreateSpecificCulture(s); }
    private static bool Alles(Type _) => true;
    private static Uebernahmeergebnis Ab(List<Fundraum> f, Projektdaten d, Uebernahmewahl? w = null, Func<Type, bool>? darf = null) => Uebernahme.Abgleichen(f, d, w ?? new("Test"), darf ?? Alles, Raumbuchdienst.Klon);
    private static Fundraum Fund(string nummer, string? geb = null, string? ges = null, params (string, object?)[] felder)
    {
        var f = new Fundraum { Gebaeude = geb, Geschoss = ges, Zeile = 1 }; f.Felder["Nummer"] = nummer; foreach (var (k, w) in felder) f.Felder[k] = w; return f;
    }

    // ---- DXF ----
    private static byte[] Plan(string entities, string? einheit = "4", string? version = "AC1027", Encoding? enc = null)
    {
        var s = new StringBuilder("0\nSECTION\n2\nHEADER\n"); if (version is not null) s.Append($"9\n$ACADVER\n1\n{version}\n"); if (einheit is not null) s.Append($"9\n$INSUNITS\n70\n{einheit}\n");
        return (enc ?? new UTF8Encoding(false)).GetBytes(s.Append("0\nENDSEC\n0\nSECTION\n2\nENTITIES\n").Append(entities).Append("0\nENDSEC\n0\nEOF\n").ToString());
    }
    private static string Linie(string layer, params (double X, double Y, double Bogen)[] p) => $"0\nLWPOLYLINE\n8\n{layer}\n90\n{p.Length}\n70\n1\n" + string.Concat(p.Select(q => FormattableString.Invariant($"10\n{q.X}\n20\n{q.Y}\n42\n{q.Bogen}\n")));
    private static string Rechteck(string layer, double x, double y, double b, double h) => Linie(layer, (x, y, 0), (x + b, y, 0), (x + b, y + h, 0), (x, y + h, 0));
    private static string Text(string layer, double x, double y, string t) => FormattableString.Invariant($"0\nTEXT\n8\n{layer}\n10\n{x}\n20\n{y}\n40\n200\n1\n{t}\n");

    [Fact]
    public void Dxf_FlaecheMitBogenUndKantenOhneZwischenpunkte()
    {
        // Rechteck 4 × 3 m mit Halbkreis über der rechten Seite; ein Punkt teilt die Unterkante
        var u = Assert.Single(Dxf.Lesen(Plan(Linie("RAUM", (0, 0, 0), (2000, 0, 0), (4000, 0, 1), (4000, 3000, 0), (0, 3000, 0)))).Umrisse);
        Assert.Equal(12e6 + Math.PI * 1500 * 1500 / 2, u.Flaeche, 1.0);
        Assert.Equal([4000, 4712, 4000, 3000], u.Kanten().Select(k => (int)Math.Round(k)));
        Assert.Equal([new(0, 0), new(4000, 0, 1), new(4000, 3000), new(0, 3000)], u.Ecken(1)); // je Kante eine Ecke
    }

    [Theory, InlineData("4", 1), InlineData("6", 1000), InlineData(null, 1000)]
    public void Dxf_RaeumeMitNummerNameFlaeche(string? einheit, double mm)
    {
        double M(double m) => m * 1000 / mm;
        var p = Dxf.Lesen(Plan(
            Rechteck("RAUM", 0, 0, M(5), M(4)) + Rechteck("RAUM", M(1), M(1), M(0.4), M(0.4)) // Stütze im Raum
            + Text("TXT", M(2), M(3), "0.1.9") + Text("TXT", M(2), M(2.5), "Büro Süd") + Text("TXT", M(2), M(2), "20,00 m²")
            + Rechteck("RAUM", M(6), 0, M(3), M(4)) + FormattableString.Invariant($"0\nINSERT\n8\nSTEMPEL\n66\n1\n2\nRST\n10\n0\n20\n0\n0\nATTRIB\n8\nSTEMPEL\n10\n{M(7)}\n20\n{M(2)}\n1\nLager\n2\nRAUMNAME\n0\nATTRIB\n8\nSTEMPEL\n10\n{M(7)}\n20\n{M(1)}\n1\nX77\n2\nRAUMNR\n0\nSEQEND\n8\n0\n")
            + Rechteck("MOEBEL", M(1), M(1), M(1), M(1)), einheit));
        Assert.Equal("RAUM", Planraeume.Layer(p)[0].Layer); Assert.Equal(mm, Planraeume.Einheit(p, "RAUM"));
        var r = Planraeume.Raeume(p, new("RAUM", mm), new() { Kurz = "EG" }, new() { Kurz = "A" });
        Assert.Equal([("0.1.9", "Büro Süd", 20m), ("X77", "Lager", 12m)], r.Select(f => (f.Nummer, f.Bezeichnung, (decimal)f.Felder["Flaeche"]!)));
        Assert.Equal([5000, 4000, 5000, 4000], r[0].KantenMm); Assert.Equal("[[0,0,0],[5000,0,0],[5000,4000,0],[0,4000,0]]", r[0].Umriss);
    }

    [Fact]
    public void Dxf_AlteKodierungUndFormatierterText()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var p = Dxf.Lesen(Plan(Rechteck("RAUM", 0, 0, 5000, 4000) + Text("T", 100, 100, "Küche"), version: "AC1015", enc: Encoding.GetEncoding(1252)));
        Assert.Equal("Küche", Assert.Single(p.Texte).Text);
        Assert.Equal("1.01\nB\u00fcro Ø5 {a}", Dxf.Klartext(@"{\fArial|b1;\H2.5;1.01}\PB\U+00FCro %%c5 \{a\}"));
    }

    [Fact]
    public void Dxf_AndereFormateWerdenVerstaendlichAbgelehnt()
    {
        void Ab(string schluessel, byte[] d) => Assert.Equal(schluessel, Assert.Throws<InvalidDataException>(() => Dxf.Lesen(d)).Message);
        Ab("I_Dwg", Encoding.ASCII.GetBytes("AC1032\0\0\0")); Ab("I_DxfBinaer", Encoding.ASCII.GetBytes("AutoCAD Binary DXF\r\n\u001a\0")); Ab("I_DxfUngueltig", Encoding.ASCII.GetBytes("irgendein Text\nnoch einer\n")); Ab("I_DxfUngueltig", []);
    }

    // ---- fremde Listen ----
    [Theory, InlineData(true), InlineData(false)]
    public async Task Csv_SpaltenErkanntUndWerteGelesen(bool utf8)
    {
        Sprache("de"); Encoding.RegisterProvider(CodePagesEncodingProvider.Instance); var d = await b.Daten();
        var t = Assert.Single(Fremdliste.Lesen((utf8 ? Encoding.UTF8 : Encoding.GetEncoding(1252)).GetBytes("Raumprogramm Neubau;;;;\r\nGebäude;Raum-Nr.;Raumname;Fläche [m²];Lichte Höhe (m);Etage;Farbe\r\nA;N1;\"Büro; groß\";24,50;2,85;EG;rot\r\nA;N2;Lager;1.024,5 m²;3;EG;\r\n;;Summe;1049;;;\r\n"), "liste.csv"));
        Assert.Equal(1, t.Kopfzeile);
        var z = Fremdliste.Vorschlag(t, 1);
        Assert.Equal(["Gebaeude", "Nummer", "Bezeichnung", "Flaeche", "HoeheMm", "Geschoss", null], z.ToList());
        var r = Fremdliste.Raeume(t, 1, z, d.Werte);
        Assert.Equal(("N1", "Büro; groß", 24.5m, 2850, "EG"), (r[0].Nummer, r[0].Bezeichnung, (decimal)r[0].Felder["Flaeche"]!, (int)r[0].Felder["HoeheMm"]!, r[0].Geschoss));
        Assert.Equal((1024.5m, 3000), ((decimal)r[1].Felder["Flaeche"]!, (int)r[1].Felder["HoeheMm"]!));
    }

    [Fact]
    public void Excel_FremdeMappeMitMehrerenBlaettern()
    {
        Sprache("en"); using var wb = new XLWorkbook(); wb.AddWorksheet("Leer"); var w = wb.AddWorksheet("Rooms");
        w.Cell(1, 1).Value = "Room No."; w.Cell(1, 2).Value = "Room name"; w.Cell(1, 3).Value = "Net area"; w.Cell(2, 1).Value = 101; w.Cell(2, 2).Value = "Office"; w.Cell(2, 3).Value = 18.25;
        using var s = new MemoryStream(); wb.SaveAs(s); var t = Assert.Single(Fremdliste.Lesen(s.ToArray(), "x.xlsx"));
        var z = Fremdliste.Vorschlag(t, 0); Assert.Equal(["Nummer", "Bezeichnung", "Flaeche"], z.ToList());
        var r = Assert.Single(Fremdliste.Raeume(t, 0, z, new([]))); Assert.Equal(("101", 18.25m), (r.Nummer, (decimal)r.Felder["Flaeche"]!));
        Assert.Equal("I_DateiUngueltig", Assert.Throws<InvalidDataException>(() => Fremdliste.Lesen([1, 2, 3], "x.xlsx")).Message);
    }

    // ---- Abgleich ----
    [Fact]
    public async Task Abgleich_NeuGeaendertDoppeltUndOhneRecht()
    {
        Sprache("de"); var d = await b.Daten(); var g = d.Projekt.Gebaeude[0]; var alt = d.Raeume.First(r => r.GebaeudeId == g.Id);
        List<Fundraum> f = [Fund(alt.Nummer, g.Kurz, null, ("Bezeichnung", "Anders")), Fund(alt.Nummer, g.Kurz), Fund("NEU1", g.Kurz, "Dachgeschoss X"), Fund("NEU2", "Anbau", "EG"), Fund("")];
        var e = Ab(f, d);
        Assert.Equal(1, e.Zeilen.Count(z => z.Art == Importart.Geaendert)); Assert.Equal(2, e.Zeilen.Count(z => z.Art == Importart.Fehler));
        Assert.Equal(2, e.Zeilen.Count(z => z is { Art: Importart.Neu, Satz: Raum })); Assert.Single(e.Zeilen, z => z.Satz is Gebaeude); Assert.Equal(2, e.Zeilen.Count(z => z.Satz is Geschoss));
        Assert.NotEqual("Anders", alt.Bezeichnung); // Vorschau ändert den geladenen Stand nicht
        var ohne = Ab([Fund("NEU2", "Anbau", "EG")], d, darf: t => t == typeof(Raum));
        Assert.Contains("Anbau", string.Join(" ", Assert.Single(ohne.Zeilen).Einzelheiten)); Assert.Equal(Importart.Fehler, ohne.Zeilen[0].Art);
        Assert.DoesNotContain(Ab([Fund(alt.Nummer, g.Kurz, null, ("Bezeichnung", "Anders"))], d, new("Test", Bestehende: false)).Zeilen, z => z.Satz is not null);
    }

    [Fact]
    public async Task Uebernahme_SpeichertStrukturRaumWandUndVerschiebtGeschoss()
    {
        Sprache("de"); var d = await b.Daten(); var g = d.Projekt.Gebaeude[0]; var alt = d.Raeume.Last(r => r.GebaeudeId == g.Id && r.Geschoss!.Kurz != g.Geschosse[0].Kurz);
        var neu = Fund("U-1", "Pavillon", "E0", ("Bezeichnung", "Saal"), ("Flaeche", 20m)); neu.KantenMm = [5000, 4000, 5000, 4000]; neu.Bereich = "Kultur"; neu.Ausstattung["Tisch"] = 3;
        var e = Ab([neu, Fund(alt.Nummer, g.Kurz, g.Geschosse[0].Kurz)], d, new("Test", Waende: true, HoeheMm: 3000, Ausstattung: true));
        Assert.DoesNotContain(e.Zeilen, z => z.Art == Importart.Fehler);
        var saetze = e.Zeilen.Where(z => z.Satz is not null).Select(z => z.Satz!).ToList();

        // Erster Versuch scheitert: nichts gespeichert, zweiter Versuch mit denselben Sätzen gelingt
        var stoerer = new Gebaeude { ProjektId = d.Projekt.Id, Kurz = g.Kurz, Name = "doppelt" };
        await Assert.ThrowsAnyAsync<Exception>(() => b.Dienst.AlleSpeichernAsync(b.Admin, [.. saetze, stoerer]));
        Assert.DoesNotContain((await b.Daten()).Projekt.Gebaeude, x => x.Kurz == "Pavillon");
        await b.Dienst.AlleSpeichernAsync(b.Admin, saetze);

        var n = await b.Daten(); var r = n.Raeume.Single(x => x.Nummer == "U-1");
        Assert.Equal(("Pavillon", "E0", "Kultur", 3000, 4), (r.Gebaeude!.Kurz, r.Geschoss!.Kurz, r.Bereich!.Kurz, r.HoeheMm, r.Waende.Count));
        Assert.Equal(18000, r.Waende.Sum(w => w.LaengeMm)); Assert.Equal(("Tisch", 3), (r.Ausstattungen[0].Bezeichnung, r.Ausstattungen[0].Anzahl));
        Assert.Equal(g.Geschosse[0].Id, n.Raeume.Single(x => x.Id == alt.Id).GeschossId);
        // Erneut übernehmen ändert nichts und legt keine Wände doppelt an
        Assert.All(Ab([neu], n, new("Test", Waende: true, Ausstattung: true)).Zeilen, z => Assert.Equal(Importart.Unveraendert, z.Art));
    }

    [Fact]
    public async Task Umriss_KommtAuchInVorhandeneRaeumeUndWaendeKennenIhreKante()
    {
        Sprache("de"); var d = await b.Daten(); var g = d.Projekt.Gebaeude[0]; var alt = d.Raeume.First(r => r.GebaeudeId == g.Id);
        const string umriss = "[[0,0,0],[5000,0,0],[5000,50,0],[5000,4000,0],[0,4000,0]]";
        var neu = Fund("U-3D", g.Kurz, g.Geschosse[0].Kurz, ("Bezeichnung", "Form")); neu.KantenMm = [5000, 50, 3950, 5000, 4000]; neu.Umriss = umriss;
        var da = Fund(alt.Nummer, g.Kurz); da.Umriss = umriss;
        var e = Ab([neu, da], d, new("Test", Waende: true)); Assert.Equal([Importart.Neu, Importart.Geaendert], e.Zeilen.Where(z => z.Satz is Raum).Select(z => z.Art)); Assert.Null(alt.Umriss);
        await b.Dienst.AlleSpeichernAsync(b.Admin, [.. e.Zeilen.Where(z => z.Satz is not null).Select(z => z.Satz!)]);
        var n = await b.Daten(); Assert.Equal(umriss, n.Raeume.Single(r => r.Id == alt.Id).Umriss);
        Assert.Equal([1, 3, 4, 5], n.Raeume.Single(r => r.Nummer == "U-3D").Waende.Select(w => w.KanteNr)); // die 5-cm-Kante bekommt keine Wand
        Assert.All(Ab([neu, da], n, new("Test", Waende: true)).Zeilen, z => Assert.Equal(Importart.Unveraendert, z.Art));
        Assert.Equal([(null, "✓")], (await b.Dienst.ProtokollAsync(b.Admin, d.Projekt.Id, alt.Id)).Where(p => p.Feld == "Umriss").Select(p => (p.Alt, p.Neu)));
    }

    [Theory, InlineData("MILLI", 1000), InlineData(null, 1)]
    public void Ifc_UmrissInMillimetern(string? vorsatz, double jeMeter)
    {
        string Z(double m) => FormattableString.Invariant($"{m * jeMeter:0.0###}"); string P(int nr, double x, double y) => $"#{nr}=IFCCARTESIANPOINT(({Z(x)},{Z(y)}));\n";
        var datei = Path.Combine(Path.GetTempPath(), $"hsrb-{Guid.NewGuid():N}.ifc");
        try
        {
            File.WriteAllText(datei, "ISO-10303-21;\nHEADER;\nFILE_DESCRIPTION((''),'2;1');\nFILE_NAME('','',(''),(''),'','','');\nFILE_SCHEMA(('IFC4'));\nENDSEC;\nDATA;\n"
                + $"#1=IFCSIUNIT(*,.LENGTHUNIT.,{(vorsatz is null ? "$" : $".{vorsatz}.")},.METRE.);\n#2=IFCUNITASSIGNMENT((#1));\n#3=IFCPROJECT('0000000000000000000001',$,'P',$,$,$,$,$,#2);\n"
                + P(10, 0, 0) + P(11, 6, 0) + P(12, 6, 3) + P(13, 4, 3) + P(14, 4, 5) + P(15, 0, 5) + "#16=IFCPOLYLINE((#10,#11,#12,#13,#14,#15,#10));\n#17=IFCARBITRARYCLOSEDPROFILEDEF(.AREA.,$,#16);\n#18=IFCDIRECTION((0.,0.,1.));\n"
                + $"#19=IFCEXTRUDEDAREASOLID(#17,$,#18,{Z(2.8)});\n#20=IFCSHAPEREPRESENTATION($,'Body','SweptSolid',(#19));\n#21=IFCPRODUCTDEFINITIONSHAPE($,$,(#20));\n#22=IFCSPACE('0000000000000000000002',$,'L1',$,$,$,#21,'Raum',.ELEMENT.,.INTERNAL.,$);\nENDSEC;\nEND-ISO-10303-21;\n");
            var f = Assert.Single(IfcLesen.Raeume(datei, new([])));
            Assert.Equal("[[0,0,0],[6000,0,0],[6000,3000,0],[4000,3000,0],[4000,5000,0],[0,5000,0]]", f.Umriss); Assert.Equal([6000, 3000, 2000, 2000, 4000, 5000], f.KantenMm); Assert.Equal(2800, f.Felder["HoeheMm"]);
        }
        finally { File.Delete(datei); }
    }

    [Fact]
    public async Task Ifc_EigenerExportErgibtDieselbenRaeume()
    {
        Sprache("de"); var d = await b.Daten(); var datei = Path.Combine(Path.GetTempPath(), $"hsrb-{Guid.NewGuid():N}.ifc"); var zip = Path.ChangeExtension(datei, ".ifczip");
        try
        {
            await File.WriteAllBytesAsync(datei, Ifc.Schreiben(d)); var f = IfcLesen.Raeume(datei, d.Werte);
            Assert.Equal(d.Raeume.Count, f.Count); Assert.Equal(d.Raeume.Select(r => r.Nummer).Order(), f.Select(x => x.Nummer).Order());
            var e = Ab(f, d); Assert.Empty(e.NichtInQuelle);
            Assert.Equal([], e.Zeilen.Where(z => z.Art is Importart.Fehler or Importart.Neu).Select(z => $"{z.Titel}: {string.Join("; ", z.Einzelheiten)}"));
            using (var z = System.IO.Compression.ZipFile.Open(zip, System.IO.Compression.ZipArchiveMode.Create)) System.IO.Compression.ZipFileExtensions.CreateEntryFromFile(z, datei, "m.ifc");
            Assert.Equal(f.Count, IfcLesen.Raeume(zip, d.Werte).Count);
            await File.WriteAllTextAsync(datei, "kein Modell"); Assert.Equal("I_IfcUngueltig", Assert.Throws<InvalidDataException>(() => IfcLesen.Raeume(datei, d.Werte)).Message);
        }
        finally { File.Delete(datei); File.Delete(zip); }
    }

    [Theory, InlineData("de"), InlineData("fr")]
    public async Task Word_RaumblattIstGueltig(string sprache)
    {
        Sprache(sprache); var d = await b.Daten(); d.Raeume[0].Bemerkung = "Zeile 1\nZeile 2 \u0001 <&>";
        var x = Word.Raumblatt(d); if (Environment.GetEnvironmentVariable("HSRB_AUSGABE") is { } o) File.WriteAllBytes(Path.Combine(o, $"raumblatt-{sprache}.docx"), x);
        using var doc = WordprocessingDocument.Open(new MemoryStream(x), false);
        Assert.Equal([], new OpenXmlValidator().Validate(doc).Select(f => $"{f.Path?.XPath}: {f.Description}").Distinct().Take(10));
        var t = doc.MainDocumentPart!.Document!.InnerText; Assert.All(d.Raeume, r => Assert.Contains(r.Nummer, t));
    }
}
