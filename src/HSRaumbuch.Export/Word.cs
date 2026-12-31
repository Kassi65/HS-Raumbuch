using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Ausgabe;

/// <summary>Raumblätter als Word-Datei zum Weiterbearbeiten, inhaltlich wie die PDF-Fassung.</summary>
public static class Word
{
    private const int Breite = 10200; // nutzbare Breite in Zwanzigstelpunkt (A4, Rand 15 mm)

    public static byte[] Raumblatt(Projektdaten d)
    {
        using var ziel = new MemoryStream();
        using (var doc = WordprocessingDocument.Create(ziel, WordprocessingDocumentType.Document))
        {
            var haupt = doc.AddMainDocumentPart(); var b = new Body(); haupt.Document = new Document(b);
            haupt.AddNewPart<StyleDefinitionsPart>().Styles = Vorlagen();
            doc.PackageProperties.Title = $"{Texte.T("A_Raumblatt")} {d.Projekt.Name}"; doc.PackageProperties.Creator = "HS-Raumbuch";
            var erster = true;
            foreach (var r in d.Raeume)
            {
                var kopf = Absatz($"{r.Nummer}  {r.Bezeichnung}", "Heading1"); if (!erster) kopf.ParagraphProperties!.PageBreakBefore = new(); erster = false;
                b.Append(kopf, Absatz(Merkmale.Ort(r, true), "Ort"));
                foreach (var g in Merkmale.Angegeben(d, r).Where(f => f.Name is not ("Nummer" or "Bezeichnung")).GroupBy(f => f.Gruppe))
                    Paare(b, Texte.Gruppe(g.Key), g.Select(f => (f.Titel(typeof(Raum)), Mit(d.Werte.Text(f, f.Lesen(r)), f.Angaben.Einheit))));
                var zeile = new Zeile(r, r, null);
                Paare(b, Texte.T("A_Berechnet"), Liste.Von(nameof(Raum)).Spalten.Where(x => x.Berechnet).Select(x => (x, w: x.Lesen(zeile, d))).Where(x => x.w is not (null or "" or 0m or 0)).Select(x => (x.x.Titel, Mit(x.x.Text(zeile, d), x.x.Einheit))));

                if (Merkmale.Solltabelle(d, r) is { Zeilen.Count: > 0 } soll) b.Append(Absatz(Texte.T("U_SollIst"), "Heading2"), Tabelle(soll.Kopf, soll.Zeilen, new bool[5]));

                var nur = d with { Raeume = [r], Einheiten = [], Tueren = [.. r.Waende.SelectMany(w => w.Tuerseiten).Select(x => x.Tuer).OfType<Tuer>().DistinctBy(t => t.Id)] };
                foreach (var l in Liste.Alle.Where(l => l.Typ != typeof(Raum) && !l.Projektliste))
                {
                    var zeilen = l.Zeilen(nur).ToList(); if (zeilen.Count == 0) continue;
                    var sp = l.GewaehlteSpalten(new(), d).Where(x => x.Schluessel is not ("Gebaeude" or "Raumeinheit" or "RaumNummer" or "RaumBezeichnung" or "Raeume")).ToList();
                    b.Append(Absatz(l.Titel, "Heading2"), Tabelle(sp.Select(x => x.TitelMitEinheit), zeilen.Select(z => sp.Select(x => x.Text(z, nur))), [.. sp.Select(x => x.IstZahl)]));
                }
            }
            if (erster) b.Append(Absatz(Texte.T("A_KeineEintraege"), null));
            var oben = haupt.AddNewPart<HeaderPart>(); oben.Header = new Header(Absatz($"{Texte.T("A_Raumblatt")}  ·  {d.Projekt.Nummer} {d.Projekt.Name}", "Ort"));
            var unten = haupt.AddNewPart<FooterPart>(); var fuss = Absatz($"HS-Raumbuch  ·  {DateTime.Now:g}  ·  ", "Ort"); fuss.Append(new SimpleField { Instruction = "PAGE" }, new Run(new Text(" / ") { Space = SpaceProcessingModeValues.Preserve }), new SimpleField { Instruction = "NUMPAGES" }); unten.Footer = new Footer(fuss);
            b.Append(new SectionProperties(new HeaderReference { Type = HeaderFooterValues.Default, Id = haupt.GetIdOfPart(oben) }, new FooterReference { Type = HeaderFooterValues.Default, Id = haupt.GetIdOfPart(unten) },
                new PageSize { Width = 11906, Height = 16838 }, new PageMargin { Top = 1134, Bottom = 1134, Left = 851, Right = 851, Header = 567, Footer = 567, Gutter = 0 }));
        }
        return ziel.ToArray();
    }

    private static string Mit(string wert, string? einheit) => einheit is null ? wert : $"{wert} {einheit}";

    private static Styles Vorlagen()
    {
        static Style S(string id, string name, int groesse, bool fett, string farbe, int vor, int nach, int? ebene = null) => new(new StyleName { Val = name }, new BasedOn { Val = "Normal" }, new NextParagraphStyle { Val = "Normal" },
            new StyleParagraphProperties(new KeepNext { Val = ebene is not null }, new SpacingBetweenLines { Before = $"{vor}", After = $"{nach}" }) { OutlineLevel = ebene is { } e ? new() { Val = e } : null },
            new StyleRunProperties(new Bold { Val = fett }, new Color { Val = farbe }, new FontSize { Val = $"{groesse}" })) { Type = StyleValues.Paragraph, StyleId = id };
        return new(new DocDefaults(new RunPropertiesDefault(new RunPropertiesBaseStyle(new RunFonts { Ascii = "Segoe UI", HighAnsi = "Segoe UI", ComplexScript = "Segoe UI" }, new FontSize { Val = "18" })), new ParagraphPropertiesDefault()),
            new Style(new StyleName { Val = "Normal" }) { Type = StyleValues.Paragraph, StyleId = "Normal", Default = true },
            S("Heading1", "heading 1", 32, true, "005FB8", 0, 60, 0), S("Heading2", "heading 2", 22, true, "005FB8", 200, 80, 1), S("Ort", "Ort", 16, false, "606060", 0, 80));
    }

    private static Paragraph Absatz(string text, string? vorlage)
    {
        var lauf = new Run(); var teile = Sauber(text).ReplaceLineEndings("\n").Split('\n');
        for (var i = 0; i < teile.Length; i++) { if (i > 0) lauf.Append(new Break()); lauf.Append(new Text(teile[i]) { Space = SpaceProcessingModeValues.Preserve }); }
        return new(new ParagraphProperties { ParagraphStyleId = vorlage is null ? null : new() { Val = vorlage } }, lauf);
    }
    /// <summary>Steuerzeichen sind in XML nicht erlaubt und würden die Datei unlesbar machen.</summary>
    private static string Sauber(string t) => string.Concat(t.Where(c => c >= ' ' || c is '\n' or '\r' or '\t'));

    private static Table Rahmen(params int[] breiten)
    {
        BorderType L<T>() where T : BorderType, new() => new T { Val = BorderValues.Single, Size = 4, Color = "C8C8C8" };
        return new(new TableProperties(new TableWidth { Width = $"{Breite}", Type = TableWidthUnitValues.Dxa }, new TableBorders(L<TopBorder>(), L<BottomBorder>(), L<InsideHorizontalBorder>()),
            new TableLayout { Type = TableLayoutValues.Fixed }, new TableCellMarginDefault(new TopMargin { Width = "40", Type = TableWidthUnitValues.Dxa }, new TableCellLeftMargin { Width = 70, Type = TableWidthValues.Dxa }, new BottomMargin { Width = "40", Type = TableWidthUnitValues.Dxa }, new TableCellRightMargin { Width = 70, Type = TableWidthValues.Dxa })),
            new TableGrid(breiten.Select(w => new GridColumn { Width = $"{w}" })));
    }
    private static TableCell Zelle(string text, int breite, bool kopf = false, bool rechts = false, bool grau = false)
    {
        var a = Absatz(text, null); if (rechts) a.ParagraphProperties!.Justification = new() { Val = JustificationValues.Right };
        if (kopf || grau) a.GetFirstChild<Run>()!.PrependChild(kopf ? new RunProperties(new Bold(), new Color { Val = "FFFFFF" }) : new RunProperties(new Color { Val = "606060" }));
        var p = new TableCellProperties(new TableCellWidth { Width = $"{breite}", Type = TableWidthUnitValues.Dxa }); if (kopf) p.Append(new Shading { Val = ShadingPatternValues.Clear, Fill = "005FB8" });
        return new(p, a);
    }

    private static void Paare(Body b, string titel, IEnumerable<(string Name, string Wert)> paare)
    {
        var l = paare.ToList(); if (l.Count == 0) return;
        b.Append(Absatz(titel, "Heading2")); var t = Rahmen([.. Enumerable.Repeat(Breite / 4, 4)]);
        foreach (var z in l.Chunk(2)) { var r = new TableRow(new TableRowProperties(new CantSplit())); foreach (var (n, w) in z.Length == 2 ? z : [z[0], ("", "")]) r.Append(Zelle(n, Breite / 4, grau: true), Zelle(w, Breite / 4)); t.Append(r); }
        b.Append(t);
    }
    private static Table Tabelle(IEnumerable<string> kopf, IEnumerable<IEnumerable<string>> zeilen, bool[] zahl)
    {
        var (k, l) = (kopf.ToList(), zeilen.Select(z => z.ToList()).ToList());
        // Breite nach Inhalt: mindestens das längste Wort, lange Texte bekommen mehr Platz
        static int Wort(string x) => x.Split(' ', '\n').Max(w => w.Length);
        var anteil = k.Select((x, i) => Math.Clamp(Math.Max((int)(Wort(x) * 1.15) + 1, l.Select(z => Math.Max(Wort(z[i]) + 1, Math.Min(z[i].Length, 26))).DefaultIfEmpty(0).Max()), 5, 32)).ToList();
        var w = anteil.Select(a => Breite * a / anteil.Sum()).ToArray(); var t = Rahmen(w);
        t.Append(new TableRow([new TableRowProperties(new CantSplit(), new TableHeader()), .. k.Select((x, i) => Zelle(x, w[i], kopf: true, rechts: zahl[i]))]));
        foreach (var z in l) t.Append(new TableRow([new TableRowProperties(new CantSplit()), .. z.Select((x, i) => Zelle(x, w[i], rechts: zahl[i]))]));
        return t;
    }
}
