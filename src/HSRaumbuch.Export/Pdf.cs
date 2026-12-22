using System.Globalization;
using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using PdfSharp.Fonts;

namespace HubeSoft.Raumbuch.Ausgabe;

public static class Pdf
{
    private static readonly Color Blau = new(0, 95, 184), Hell = new(247, 248, 250), Linie = new(200, 200, 200), Grau = new(96, 96, 96);

    static Pdf()
    {
        GlobalFontSettings.FontResolver ??= new Schriften();
    }

    public static byte[] Liste(Projektdaten d, Liste liste, Listenauswahl auswahl)
    {
        var doc = Neu(d, liste.Titel, quer: true);
        var spalten = liste.GewaehlteSpalten(auswahl, d.Kosten);
        var zeilen = liste.Zeilen(d, auswahl);
        Tabelle(doc.LastSection, spalten.Select(s => s.TitelMitEinheit).ToList(), zeilen.Select(z => spalten.Select(s => s.Text(z, d)).ToArray()), spalten.Select(s => s.IstZahl).ToArray(), 267);
        return Bytes(doc);
    }

    public static byte[] Auswertungen(Projektdaten d, string titel, IEnumerable<Auswertung> auswertungen, bool quer = false)
    {
        var doc = Neu(d, titel, quer);
        foreach (var t in auswertungen)
        {
            doc.LastSection.AddParagraph(t.Titel, "Heading2");
            var zahl = Enumerable.Range(0, t.Spalten.Count).Select(i => t.Zeilen.Any(z => z[i] is int or decimal)).ToArray();
            Tabelle(doc.LastSection, t.Spalten, t.Zeilen.Select(z => z.Select(w => d.Werte.Text(w)).ToArray()), zahl, quer ? 267 : 180);
        }
        return Bytes(doc);
    }

    /// <summary>Sicherheitsrelevante Angaben zu Räumen, Fenstern und Türen.</summary>
    public static byte[] Sicherheit(Projektdaten d)
    {
        var doc = Neu(d, Texte.T("A_Sicherheit"), quer: true);
        void Teil(string typ, string[] spalten, Func<Zeile, bool> nur)
        {
            var l = Fachlogik.Liste.Von(typ);
            var sp = spalten.Select(n => l.Spalten.First(s => s.Schluessel == n)).ToList();
            doc.LastSection.AddParagraph(l.Titel, "Heading2");
            Tabelle(doc.LastSection, sp.Select(s => s.TitelMitEinheit).ToList(), l.Zeilen(d).Where(nur).Select(z => sp.Select(s => s.Text(z, d)).ToArray()), sp.Select(s => s.IstZahl).ToArray(), 267);
        }
        Teil(nameof(Raum), ["Gebaeude", "Nummer", "Bezeichnung", "Bewegungsmelder", "Scharfschaltung"], z => z.Raum!.Scharfschaltung || z.Raum.Bewegungsmelder > 0);
        Teil(nameof(Tuer), ["Gebaeude", "Nummer", "Raeume", "Brandschutz", "Einbruchschutz", "Magnetkontakte", "Riegelkontakte", "Sperrelemente", "Panikfunktion"], z => z.Satz is Tuer t && Echt(t.Einbruchschutz) | Echt(t.Brandschutz) | t.Magnetkontakte > 0 | t.Riegelkontakte > 0 | t.Sperrelemente > 0 | t.Panikfunktion);
        Teil(nameof(Tuerseite), ["Gebaeude", "RaumNummer", "RaumBezeichnung", "Wand", "Tuer", "Zugangskontrolle", "Bandseite", "Tueroeffner", "Scharfschaltung"], z => z.Satz is Tuerseite t && (Echt(t.Zugangskontrolle) || t.Tueroeffner || t.Scharfschaltung));
        Teil(nameof(Fenster), ["Gebaeude", "RaumNummer", "Nummer", "Einbruchschutz", "Brandschutz", "Magnetkontakte", "Riegelkontakte", "Glasbruchmelder"], z => z.Satz is Fenster f && Echt(f.Einbruchschutz) | Echt(f.Brandschutz) | f.Magnetkontakte > 0 | f.Riegelkontakte > 0 | f.Glasbruchmelder > 0);
        return Bytes(doc);
        static bool Echt(string? s) => s is not null && !s.StartsWith("kein", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Raumstammblatt, je Raum eine neue Seite. Leere Angaben entfallen.</summary>
    public static byte[] Raumblatt(Projektdaten d)
    {
        var doc = Neu(d, Texte.T("A_Raumblatt"), quer: false);
        var erster = true;
        foreach (var r in d.Raeume)
        {
            if (!erster) doc.LastSection.AddPageBreak();
            erster = false;
            var s = doc.LastSection;
            s.AddParagraph($"{r.Nummer}  {r.Bezeichnung}", "Heading1");
            var ort = s.AddParagraph(string.Join("  ·  ", new[] { r.Gebaeude?.Name, r.Geschoss?.Name, r.Bereich?.Name, r.Raumtyp?.Name }.Where(x => !string.IsNullOrEmpty(x))));
            ort.Format.Font.Color = Grau; ort.Format.SpaceAfter = "3mm";

            var felder = Feld.Von<Raum>().Where(f => f.Lesen(r) is not (null or "" or false)).ToList();
            foreach (var g in felder.GroupBy(f => f.Gruppe))
                Paare(s, Texte.Gruppe(g.Key), g.Where(f => f.Name is not ("Nummer" or "Bezeichnung")).Select(f => (Texte.Feld(typeof(Raum), f.Name), Mit(d.Werte.Text(f, f.Lesen(r)), f.Angaben.Einheit))));
            var zeile = new Zeile(r, r, null);
            Paare(s, Texte.T("A_Berechnet"), Fachlogik.Liste.Von(nameof(Raum)).Spalten.Where(x => x.Berechnet).Select(x => (x.Titel, x.Text(zeile, d), x.Einheit)).Where(x => x.Item2 is not ("" or "0" or "0,00" or "0.00")).Select(x => (x.Titel, Mit(x.Item2, x.Einheit))));

            var nur = d with { Raeume = [r], Tueren = [.. r.Waende.SelectMany(w => w.Tuerseiten).Select(x => x.Tuer).OfType<Tuer>().DistinctBy(t => t.Id)] };
            foreach (var l in Fachlogik.Liste.Alle.Where(l => l.Typ != typeof(Raum) && !l.Projektliste))
            {
                var zeilen = l.Zeilen(nur).ToList();
                if (zeilen.Count == 0) continue;
                var sp = l.GewaehlteSpalten(new(), d.Kosten).Where(x => x.Schluessel is not ("Gebaeude" or "RaumNummer" or "RaumBezeichnung" or "Raeume")).ToList();
                s.AddParagraph(l.Titel, "Heading2");
                Tabelle(s, sp.Select(x => x.TitelMitEinheit).ToList(), zeilen.Select(z => sp.Select(x => x.Text(z, nur)).ToArray()), sp.Select(x => x.IstZahl).ToArray(), 180);
            }
        }
        if (erster) doc.LastSection.AddParagraph(Texte.T("A_KeineEintraege"));
        return Bytes(doc);
    }

    private static string Mit(string wert, string? einheit) => einheit is null ? wert : $"{wert} {einheit}";

    private static void Paare(Section s, string titel, IEnumerable<(string Name, string Wert)> paare)
    {
        var l = paare.ToList();
        if (l.Count == 0) return;
        s.AddParagraph(titel, "Heading2");
        var t = s.AddTable(); t.Borders.Bottom = new() { Color = Linie, Width = 0.25 }; t.Rows.LeftIndent = 0;
        foreach (var b in new[] { 45, 45, 45, 45 }) t.AddColumn(Unit.FromMillimeter(b));
        for (var i = 0; i < l.Count;)
        {
            var z = t.AddRow(); z.TopPadding = z.BottomPadding = "0.6mm";
            Name(z.Cells[0], l[i].Name);
            if (l[i].Wert.Length > 40 || i + 1 >= l.Count || l[i + 1].Wert.Length > 40) { z.Cells[1].MergeRight = 2; Zelle(z.Cells[1], l[i++].Wert, 100); }
            else { Zelle(z.Cells[1], l[i++].Wert, 28); Name(z.Cells[2], l[i].Name); Zelle(z.Cells[3], l[i++].Wert, 28); }
        }
        void Name(Cell c, string n) { var p = c.AddParagraph(n); p.Format.Font.Color = Grau; }
    }

    private static void Tabelle(Section s, IReadOnlyList<string> kopf, IEnumerable<string[]> zeilen, bool[] zahl, double breiteMm)
    {
        var alle = zeilen.ToList();
        if (alle.Count == 0) { s.AddParagraph(Texte.T("A_KeineEintraege")).Format.Font.Color = Grau; return; }
        // Spaltenbreite nach Inhalt, begrenzt, dann auf die Seitenbreite verteilt
        var gewicht = kopf.Select((k, i) => Math.Clamp(Math.Max(k.Split(' ').Max(w => w.Length) + 1.0, alle.Take(200).Max(z => Math.Min(z[i].Length, 34))), 5, 34)).ToArray();
        var summe = gewicht.Sum();
        var klein = kopf.Count > 11 ? 6.0 : 7.5;
        var t = s.AddTable(); t.Borders.Bottom = new() { Color = Linie, Width = 0.25 }; t.Rows.LeftIndent = 0; t.Format.Font.Size = klein;
        foreach (var (g, i) in gewicht.Select((g, i) => (g, i))) { var c = t.AddColumn(Unit.FromMillimeter(breiteMm * g / summe)); if (zahl[i]) c.Format.Alignment = ParagraphAlignment.Right; }
        int Zeichen(int i) => Math.Max(4, (int)(breiteMm * gewicht[i] / summe / (klein * 0.21)));
        var h = t.AddRow(); h.HeadingFormat = true; h.Shading.Color = Blau; h.Format.Font.Color = Colors.White; h.Format.Font.Bold = true; h.VerticalAlignment = VerticalAlignment.Bottom;
        for (var i = 0; i < kopf.Count; i++) Zelle(h.Cells[i], kopf[i], Zeichen(i));
        var n = 0;
        foreach (var z in alle)
        {
            var r = t.AddRow(); r.TopPadding = r.BottomPadding = "0.6mm"; if (n++ % 2 == 1) r.Shading.Color = Hell;
            for (var i = 0; i < z.Length; i++) Zelle(r.Cells[i], z[i], Zeichen(i));
        }
        s.AddParagraph().Format.SpaceAfter = "2mm";
    }

    /// <summary>MigraDoc trennt keine langen Wörter; ohne Trennstellen liefen sie in die Nachbarspalte.</summary>
    private static void Zelle(Cell c, string text, int zeichen)
    {
        var p = c.AddParagraph();
        foreach (var (wort, i) in text.ReplaceLineEndings("\n").Split(' ').Select((w, i) => (w, i)))
        {
            if (i > 0) p.AddText(" ");
            if (wort.Length <= zeichen) { p.AddText(wort); continue; }
            foreach (var teil in wort.Chunk(Math.Max(3, zeichen - 1)).Select((x, j) => (j, new string(x)))) { if (teil.j > 0) p.AddText("\u00AD"); p.AddText(teil.Item2); }
        }
    }

    private static Document Neu(Projektdaten d, string titel, bool quer)
    {
        var doc = new Document(); doc.Info.Title = $"{titel} – {d.Projekt.Name}"; doc.Info.Author = "HS-Raumbuch";
        var n = doc.Styles["Normal"]!; n.Font.Name = "Segoe UI"; n.Font.Size = 8.5;
        void Stil(string name, double groesse, string davor) { var s = doc.Styles[name]!; s.Font.Size = groesse; s.Font.Bold = true; s.Font.Color = Blau; s.ParagraphFormat.SpaceBefore = davor; s.ParagraphFormat.SpaceAfter = "1.5mm"; s.ParagraphFormat.KeepWithNext = true; }
        Stil("Heading1", 15, "0mm"); Stil("Heading2", 10.5, "3.5mm");
        var sec = doc.AddSection();
        sec.PageSetup = doc.DefaultPageSetup.Clone();
        sec.PageSetup.PageWidth = quer ? "297mm" : "210mm"; sec.PageSetup.PageHeight = quer ? "210mm" : "297mm";
        sec.PageSetup.LeftMargin = sec.PageSetup.RightMargin = "15mm"; sec.PageSetup.TopMargin = "26mm"; sec.PageSetup.BottomMargin = "18mm"; sec.PageSetup.HeaderDistance = "10mm"; sec.PageSetup.FooterDistance = "8mm";
        var rechts = Unit.FromMillimeter(quer ? 267 : 180);
        var k = sec.Headers.Primary.AddParagraph(); k.Format.TabStops.ClearAll(); k.Format.TabStops.AddTabStop(rechts, TabAlignment.Right);
        k.Format.Borders.Bottom = new() { Color = Blau, Width = 1 }; k.Format.Borders.DistanceFromBottom = "1.5mm";
        var t = k.AddFormattedText(titel, TextFormat.Bold); t.Font.Size = 11; t.Font.Color = Blau;
        k.AddTab(); k.AddText(string.Join("  ", new[] { d.Projekt.Nummer, d.Projekt.Name }.Where(x => !string.IsNullOrEmpty(x))).Replace(' ', '\u00A0'));
        var f = sec.Footers.Primary.AddParagraph(); f.Format.Font.Size = 7.5; f.Format.Font.Color = Grau; f.Format.TabStops.ClearAll(); f.Format.TabStops.AddTabStop(rechts, TabAlignment.Right);
        f.AddText($"HS-Raumbuch  ·  {Texte.T("A_Stand")} {DateTime.Now.ToString("g", CultureInfo.CurrentCulture)}"); f.AddTab(); f.AddText(Texte.T("A_Seite") + " "); f.AddPageField(); f.AddText(" / "); f.AddNumPagesField();
        return doc;
    }

    private static byte[] Bytes(Document doc)
    {
        var r = new PdfDocumentRenderer { Document = doc };
        r.PdfDocument.Language = Texte.Sprache;
        r.RenderDocument();
        using var s = new MemoryStream(); r.PdfDocument.Save(s, false); return s.ToArray();
    }

    /// <summary>Lädt Segoe UI, ersatzweise Arial, aus dem Schriftordner von Windows.</summary>
    private sealed class Schriften : IFontResolver
    {
        private static readonly string Ordner = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        public FontResolverInfo? ResolveTypeface(string familie, bool fett, bool kursiv) => new(fett ? "fett" : "normal", false, kursiv);
        public byte[]? GetFont(string name) => File.ReadAllBytes((name == "fett" ? new[] { "segoeuib.ttf", "arialbd.ttf" } : ["segoeui.ttf", "arial.ttf"]).Select(f => Path.Combine(Ordner, f)).First(File.Exists));
    }
}
