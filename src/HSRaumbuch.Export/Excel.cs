using ClosedXML.Excel;
using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Ausgabe;

public static class Excel
{
    internal const string Wertelisten = "_Werte";
    internal const int Kopfzeile = 2; // Zeile 1 (ausgeblendet) trägt die technischen Spaltennamen

    public static byte[] Liste(Projektdaten d, Liste liste, Listenauswahl auswahl)
    {
        using var wb = Neu(d);
        var spalten = liste.GewaehlteSpalten(auswahl, d);
        var ws = wb.AddWorksheet(Blattname(liste.Titel));
        Tabelle(ws, 1, spalten, liste.Zeilen(d, auswahl), d);
        ws.SheetView.FreezeRows(1);
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape; ws.PageSetup.FitToPages(1, 0); ws.PageSetup.SetRowsToRepeatAtTop(1, 1);
        return Bytes(wb);
    }

    /// <summary>
    /// Arbeitsmappe zum Ausfüllen und Zurücklesen: ein Blatt je Fachliste, vorn (ausgeblendet) Id und Version,
    /// Auswahllisten für Katalogfelder. Zeilen ohne Id werden beim Import neu angelegt.
    /// </summary>
    public static byte[] Vorlage(Projektdaten d, bool leer)
    {
        using var wb = Neu(d);
        var werte = wb.AddWorksheet(Wertelisten);
        var bereiche = new Dictionary<string, IXLRange>();
        IXLRange? Werteliste(Feld f)
        {
            var (name, eintraege) = f.Auswahl is { } eigene ? (f.Name, eigene) : f.Angaben.Katalog is { } k ? (k, d.Werte.Auswahl(k).Select(x => x.Text(Texte.Sprache)))
                : f.Typ == typeof(bool) ? ("Bool", [Texte.T("A_Ja"), Texte.T("A_Nein")])
                : f.Typ.IsEnum ? (f.Typ.Name, Enum.GetValues(f.Typ).Cast<Enum>().Select(Texte.Wert)) : ("", (IEnumerable<string>)[]);
            if (name.Length == 0) return null;
            if (bereiche.TryGetValue(name, out var b)) return b;
            var spalte = bereiche.Count + 1; var zeile = 1;
            foreach (var e in eintraege) werte.Cell(zeile++, spalte).SetValue(e);
            return bereiche[name] = werte.Range(1, spalte, Math.Max(1, zeile - 1), spalte);
        }

        foreach (var liste in Fachlogik.Liste.Fuer(d.Kosten).Where(l => l.Importierbar))
        {
            var ws = wb.AddWorksheet(Blattname(liste.Titel));
            var spalten = Importspalten(liste, d).ToList();
            ws.Cell(1, 1).SetValue("#" + liste.Name); ws.Cell(1, 2).SetValue("Version");
            ws.Cell(Kopfzeile, 1).SetValue("Id"); ws.Cell(Kopfzeile, 2).SetValue("Version");
            for (var i = 0; i < spalten.Count; i++) ws.Cell(1, i + 3).SetValue(spalten[i].Schluessel);
            var zeilen = leer ? [] : liste.Zeilen(d).ToList();
            Tabelle(ws, Kopfzeile, spalten, zeilen, d, 3);
            for (var i = 0; i < zeilen.Count; i++) { ws.Cell(Kopfzeile + 1 + i, 1).SetValue(zeilen[i].Satz.Id); ws.Cell(Kopfzeile + 1 + i, 2).SetValue(zeilen[i].Satz.Version); }
            for (var i = 0; i < spalten.Count; i++)
                if (spalten[i].Feld is { } f && Werteliste(f) is { } b)
                {
                    var v = ws.Range(Kopfzeile + 1, i + 3, Kopfzeile + Math.Max(1000, zeilen.Count + 500), i + 3).CreateDataValidation();
                    v.List(b, true); v.IgnoreBlanks = true;
                }
            ws.Row(1).Hide(); ws.Columns(1, 2).Hide();
            ws.SheetView.FreezeRows(Kopfzeile);
        }
        werte.Position = wb.Worksheets.Count; werte.Hide();
        return Bytes(wb);
    }

    /// <summary>Spalten der Vorlage: Zuordnung (Gebäude, Raum …) und Fachfelder, keine berechneten Werte.</summary>
    internal static IEnumerable<Spalte> Importspalten(Liste l, Projektdaten d) => l.SpaltenFuer(d).Where(s => !s.Berechnet && s.Schluessel is not ("RaumBezeichnung" or Fachlogik.Liste.GlobalId));

    /// <summary>
    /// Raumbuch als Merkmalliste: je Raum gegliedert nach Identifikation, Anforderungen, Bauteilen, Technik und Ausstattung.
    /// Die Gliederung orientiert sich an VDI 6070; eine Konformität ist damit nicht zugesichert.
    /// </summary>
    public static byte[] Merkmalliste(Projektdaten d)
    {
        using var wb = Neu(d);
        var ws = wb.AddWorksheet(Blattname(Texte.T("A_Merkmalliste")));
        string[] kopf = [Texte.T("Typ_Gebaeude"), Texte.T("Typ_Geschoss"), Texte.T("F_Raum_Nummer"), Texte.T("Typ_Raum"), Texte.T("A_Abschnitt"), Texte.T("A_Element"), Texte.T("A_Merkmal"), Texte.T("A_Wert"), Texte.T("A_Einheit")];
        for (var i = 0; i < kopf.Length; i++) ws.Cell(1, i + 1).SetValue(kopf[i]);
        var z = 2;
        foreach (var m in Merkmale.Von(d))
        {
            ws.Cell(z, 1).SetValue(m.Raum.Gebaeude?.Kurz); ws.Cell(z, 2).SetValue(m.Raum.Geschoss?.Kurz); ws.Cell(z, 3).SetValue(m.Raum.Nummer); ws.Cell(z, 4).SetValue(m.Raum.Bezeichnung);
            ws.Cell(z, 5).SetValue(m.Abschnitt); ws.Cell(z, 6).SetValue(m.Element); ws.Cell(z, 7).SetValue(m.Name);
            Setzen(ws.Cell(z, 8), m.Wert, m.Katalog, m.Nachkomma, d.Werte); ws.Cell(z, 9).SetValue(m.Einheit); z++;
        }
        Kopf(ws.Range(1, 1, 1, kopf.Length)); ws.SheetView.FreezeRows(1);
        if (z > 2) ws.Range(1, 1, z - 1, kopf.Length).SetAutoFilter();
        Breiten(ws, 1, kopf.Length);
        return Bytes(wb);
    }

    /// <summary>Je Auswertung ein Blatt.</summary>
    public static byte[] Auswertungen(Projektdaten d, IEnumerable<Auswertung> auswertungen)
    {
        using var wb = Neu(d);
        foreach (var t in auswertungen)
        {
            var ws = wb.AddWorksheet(Blattname(t.Titel));
            for (var i = 0; i < t.Spalten.Count; i++) ws.Cell(1, i + 1).SetValue(t.Spalten[i]);
            for (var y = 0; y < t.Zeilen.Count; y++)
                for (var x = 0; x < t.Zeilen[y].Length; x++) Setzen(ws.Cell(y + 2, x + 1), t.Zeilen[y][x], null, 2, d.Werte);
            Kopf(ws.Range(1, 1, 1, t.Spalten.Count)); ws.SheetView.FreezeRows(1); Breiten(ws, 1, t.Spalten.Count);
        }
        return Bytes(wb);
    }

    /// <summary>Grundlage zur Ausschreibung: je Gewerk ein Blatt mit leerer Preisspalte, die eigenen Preise stehen nirgends darin.</summary>
    public static byte[] Leistungsverzeichnis(Projektdaten d, IReadOnlyList<Leistungsgruppe> gruppen)
    {
        using var wb = Neu(d); var namen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var g in gruppen)
        {
            var name = Blattname(g.Titel); for (var i = 2; !namen.Add(name); i++) name = Blattname($"{i} {g.Titel}");
            var ws = wb.AddWorksheet(name);
            ws.Cell(1, 1).SetValue($"{Texte.T("A_Lv")}: {g.Titel}").Style.Font.SetBold().Font.SetFontSize(14); ws.Cell(2, 1).SetValue($"{d.Projekt.Nummer} {d.Projekt.Name}".Trim());
            string[] kopf = [Texte.T("A_Oz"), Texte.T("A_Leistung"), Texte.T("A_Menge"), Texte.T("F_Einheit"), Texte.T("F_Einheitspreis") + " [€]", Texte.T("A_Gesamtpreis") + " [€]"];
            for (var i = 0; i < kopf.Length; i++) ws.Cell(4, i + 1).SetValue(kopf[i]);
            Kopf(ws.Range(4, 1, 4, kopf.Length)); var z = 5;
            foreach (var p in g.Positionen)
            {
                ws.Cell(z, 1).SetValue(p.Oz).Style.NumberFormat.Format = "@"; ws.Cell(z, 2).SetValue(p.Kurztext).Style.Font.SetBold();
                Setzen(ws.Cell(z, 3), p.Menge, null, 3, d.Werte); ws.Cell(z, 4).SetValue(Texte.Wert(p.Einheit)); ws.Cell(z, 5).Style.NumberFormat.Format = "#,##0.00"; ws.Cell(z, 5).Style.Fill.BackgroundColor = XLColor.FromArgb(255, 250, 220);
                ws.Cell(z, 6).FormulaA1 = $"IF(E{z}=\"\",\"\",ROUND(C{z}*E{z},2))"; ws.Cell(z, 6).Style.NumberFormat.Format = "#,##0.00"; z++;
                if (p.Langtext is { } lang) ws.Cell(z++, 2).SetValue(lang);
            }
            ws.Cell(z, 2).SetValue(Texte.T("A_Netto")).Style.Font.SetBold(); ws.Cell(z, 6).FormulaA1 = $"SUM(F5:F{z - 1})"; ws.Cell(z, 6).Style.NumberFormat.Format = "#,##0.00"; ws.Cell(z, 6).Style.Font.SetBold(); ws.Range(z, 1, z, 6).Style.Border.TopBorder = XLBorderStyleValues.Thin;
            ws.Column(1).Width = 12; ws.Column(2).Width = 62; ws.Column(2).Style.Alignment.SetWrapText(); ws.Column(3).Width = 14; ws.Column(4).Width = 10; ws.Columns(5, 6).Width = 18; ws.Range(5, 1, z, 6).Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
            ws.SheetView.FreezeRows(4); ws.PageSetup.SetRowsToRepeatAtTop(4, 4); ws.PageSetup.FitToPages(1, 0);
        }
        if (gruppen.Count == 0) wb.AddWorksheet(Blattname(Texte.T("A_Lv"))).Cell(1, 1).SetValue(Texte.T("A_KeineEintraege"));
        return Bytes(wb);
    }

    private static XLWorkbook Neu(Projektdaten d)
    {
        var wb = new XLWorkbook();
        wb.Properties.Title = d.Projekt.Name; wb.Properties.Author = "HS-Raumbuch"; wb.Style.Font.FontName = "Segoe UI"; wb.Style.Font.FontSize = 10;
        return wb;
    }

    private static void Tabelle(IXLWorksheet ws, int kopf, IReadOnlyList<Spalte> spalten, IReadOnlyList<Zeile> zeilen, Projektdaten d, int ab = 1)
    {
        for (var i = 0; i < spalten.Count; i++) ws.Cell(kopf, ab + i).SetValue(spalten[i].TitelMitEinheit);
        for (var y = 0; y < zeilen.Count; y++)
            for (var i = 0; i < spalten.Count; i++)
                Setzen(ws.Cell(kopf + 1 + y, ab + i), spalten[i].Lesen(zeilen[y], d), spalten[i].Feld?.Angaben.Katalog, spalten[i].Nachkomma, d.Werte);
        Kopf(ws.Range(kopf, ab, kopf, ab + spalten.Count - 1));
        ws.Range(kopf, ab, kopf + Math.Max(1, zeilen.Count), ab + spalten.Count - 1).SetAutoFilter();
        Breiten(ws, ab, ab + spalten.Count - 1);
    }

    private static void Breiten(IXLWorksheet ws, int von, int bis)
    {
        ws.Columns(von, bis).AdjustToContents(1, 200, 8, 60);
    }

    private static void Kopf(IXLRange r)
    {
        r.Style.Font.Bold = true; r.Style.Font.FontColor = XLColor.White; r.Style.Fill.BackgroundColor = XLColor.FromArgb(0, 95, 184);
    }

    /// <summary>Texte werden immer als Text geschrieben; eine Eingabe wie „=1+1“ wird nie zur Formel.</summary>
    private static void Setzen(IXLCell c, object? wert, string? katalog, int nachkomma, Werte w)
    {
        switch (wert)
        {
            case null: break;
            case int i: c.SetValue(i); c.Style.NumberFormat.Format = "#,##0"; break;
            case decimal m: c.SetValue(m); c.Style.NumberFormat.Format = nachkomma < 0 ? "General" : nachkomma == 0 ? "#,##0" : "#,##0." + new string('0', nachkomma); break;
            case DateOnly t: c.SetValue(t.ToDateTime(TimeOnly.MinValue)); c.Style.NumberFormat.NumberFormatId = 14; break;
            default: c.SetValue(w.Text(wert, katalog)); c.Style.NumberFormat.Format = "@"; break;
        }
    }

    internal static string Blattname(string t)
    {
        var n = string.Concat(t.Select(c => "/\\?*[]:".Contains(c) ? '-' : c));
        return n.Length > 31 ? n[..31] : n;
    }

    private static byte[] Bytes(XLWorkbook wb) { using var s = new MemoryStream(); wb.SaveAs(s); return s.ToArray(); }
}
