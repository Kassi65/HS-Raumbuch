using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Ausgabe;

/// <summary>Ein Raum aus einer fremden Quelle (Liste, Plan, Gebäudemodell), noch ohne Bezug zum Projekt.</summary>
public sealed class Fundraum
{
    public string? Gebaeude { get; set; }
    public string? GebaeudeName { get; set; }
    public string? Geschoss { get; set; }
    public string? GeschossName { get; set; }
    public int? HoehenlageMm { get; set; }
    public string? Bereich { get; set; }
    public string? Raumtyp { get; set; }
    /// <summary>Raumfelder nach Feldname, schon im richtigen Datentyp.</summary>
    public Dictionary<string, object?> Felder { get; } = [];
    public string Nummer => Felder.GetValueOrDefault(nameof(Raum.Nummer)) as string ?? "";
    public string Bezeichnung => Felder.GetValueOrDefault(nameof(Raum.Bezeichnung)) as string ?? "";
    /// <summary>Kantenlängen des Umrisses in mm, für Wände.</summary>
    public List<int> KantenMm { get; set; } = [];
    /// <summary>Umriss für die 3D-Ansicht, siehe <see cref="Grundriss"/>. Je Kante ein Eintrag in <see cref="KantenMm"/>.</summary>
    public string? Umriss { get; set; }
    /// <summary>Lage des Umrisses und Kennung im Gebäudemodell; nur bei IFC.</summary>
    public string? Lage { get; set; }
    public string? IfcId { get; set; }
    public Dictionary<string, int> Ausstattung { get; } = [];
    public int Zeile { get; set; }
    /// <summary>Angaben, die nicht übernommen werden können; der Raum selbst schon.</summary>
    public List<string> Hinweise { get; } = [];
    public List<string> Fehler { get; } = [];
}

public sealed record Uebernahmewahl(string Quelle, bool Waende = false, int? HoeheMm = null, bool Ausstattung = false, bool Bestehende = true);
/// <summary>Zeilen für die Vorschau; dazu Räume des Projekts, die in der Quelle fehlen (sie werden nie gelöscht).</summary>
public sealed record Uebernahmeergebnis(List<Importzeile> Zeilen, List<string> NichtInQuelle);

/// <summary>
/// Gleicht gefundene Räume mit dem Projekt ab. Zugeordnet wird im Gebäude zuerst über die Kennung im Modell, sonst über die Raumnummer. Fehlende Gebäude, Geschosse und Bereiche entstehen neu;
/// bei vorhandenen Räumen ändern sich nur Felder, die die Quelle liefert.
/// </summary>
public static class Uebernahme
{
    public static Uebernahmeergebnis Abgleichen(IReadOnlyList<Fundraum> funde, Projektdaten d, Uebernahmewahl wahl, Func<Type, bool> darf, Func<Datensatz, Datensatz> klon)
    {
        var struktur = new List<Importzeile>(); var raumzeilen = new List<Importzeile>(); var teile = new List<Importzeile>();
        var gebaeude = d.Projekt.Gebaeude.ToList(); var geschosse = gebaeude.ToDictionary(g => g, g => g.Geschosse.ToList()); var bereiche = gebaeude.ToDictionary(g => g, g => g.Bereiche.ToList());
        var raeume = d.Raeume.ToDictionary(r => (gebaeude.First(g => g.Id == r.GebaeudeId), r.Nummer.ToUpperInvariant())); var gesehen = new HashSet<(Gebaeude, string)>(); var gefunden = new HashSet<int>();
        var kennungen = d.Raeume.Where(r => r.IfcId is not null).GroupBy(r => (gebaeude.First(g => g.Id == r.GebaeudeId), r.IfcId!)).ToDictionary(g => g.Key, g => g.First());
        var beruehrt = new HashSet<Geschoss>();
        var imModell = funde.Select(f => f.IfcId).OfType<string>().ToHashSet(StringComparer.Ordinal);
        static bool Gleich(string? a, string? b) => !string.IsNullOrWhiteSpace(a) && string.Equals(a.Trim(), b?.Trim(), StringComparison.CurrentCultureIgnoreCase);
        T? Anlegen<T>(T neu, string titel, Fundraum f, List<string> fehler) where T : Datensatz
        {
            if (!darf(typeof(T))) { fehler.Add(Texte.F("I_DarfNichtAnlegen", $"{Texte.Art(typeof(T))} {titel}")); return null; }
            struktur.Add(new(Texte.Art(typeof(T)), f.Zeile, Importart.Neu, titel, [], neu)); return neu;
        }
        // Kurzbezeichnungen sind auf 20 Zeichen begrenzt und je Gebäude eindeutig
        static string Kurz(string t, IEnumerable<string> da) { t = t.Trim(); var k = t.Length <= 20 ? t : t[..20].Trim(); for (var i = 2; da.Contains(k, StringComparer.OrdinalIgnoreCase); i++) k = $"{(t.Length <= 16 ? t : t[..16].Trim())}-{i}"; return k; }

        foreach (var f in funde)
        {
            var fehler = f.Fehler.ToList(); var titel = $"{f.Nummer} {f.Bezeichnung}".Trim();
            if (f.Nummer.Length == 0) fehler.Add($"{Texte.T("F_Raum_Nummer")}: {Texte.T("Pruef_Pflicht")}");
            void Ende() => raumzeilen.Add(new(wahl.Quelle, f.Zeile, Importart.Fehler, titel, fehler, null));
            if (fehler.Count > 0) { Ende(); continue; }

            var gname = f.Gebaeude ?? f.GebaeudeName;
            var g = gname is null ? gebaeude.Count == 1 ? gebaeude[0] : null : gebaeude.FirstOrDefault(x => Gleich(f.Gebaeude, x.Kurz) || Gleich(f.Gebaeude, x.Name) || Gleich(f.GebaeudeName, x.Name));
            if (g is null)
            {
                if (gname is null) { fehler.Add(Texte.F("I_GebaeudeFehlt", "–")); Ende(); continue; }
                g = Anlegen(new Gebaeude { ProjektId = d.Projekt.Id, Kurz = Kurz(gname, gebaeude.Select(x => x.Kurz)), Name = f.GebaeudeName ?? gname }, gname, f, fehler);
                if (g is null) { Ende(); continue; }
                gebaeude.Add(g); geschosse[g] = []; bereiche[g] = [];
            }
            var gleicheNummer = raeume.GetValueOrDefault((g, f.Nummer.ToUpperInvariant()));
            var alt = f.IfcId is { } kennung && kennungen.TryGetValue((g, kennung), out var bekannt) ? bekannt : gleicheNummer;
            // Die alte Nummer eines umnummerierten Raums ist erst nach dem Übernehmen frei
            if (alt is not null && alt == gleicheNummer && alt.IfcId is { } seine && seine != f.IfcId && imModell.Contains(seine)) { fehler.Add(Texte.F("I_NummerNochVergeben", f.Nummer)); Ende(); continue; }
            if (alt is not null) gefunden.Add(alt.Id);
            // Umnummeriert wird nur auf eine freie Nummer, sonst entstünden zwei gleiche
            if (gleicheNummer is not null && gleicheNummer != alt) { gefunden.Add(gleicheNummer.Id); fehler.Add(Texte.F("I_NummerVergeben", alt!.Nummer, f.Nummer)); Ende(); continue; }
            if (!gesehen.Add((g, f.Nummer.ToUpperInvariant()))) { fehler.Add($"{Texte.T("F_Raum_Nummer")}: {Texte.T("Pruef_Doppelt")}"); Ende(); continue; }

            Geschoss? e = null; var ename = f.Geschoss ?? f.GeschossName;
            if (ename is not null)
            {
                e = geschosse[g].FirstOrDefault(x => Gleich(f.Geschoss, x.Kurz) || Gleich(f.Geschoss, x.Name) || Gleich(f.GeschossName, x.Name));
                if (e is null)
                {
                    var hoehe = f.HoehenlageMm ?? (geschosse[g].Count == 0 ? 0 : geschosse[g].Max(x => x.HoehenlageMm) + 3000);
                    e = Anlegen(new Geschoss { Gebaeude = g, GebaeudeId = g.Id, Kurz = Kurz(ename, geschosse[g].Select(x => x.Kurz)), Name = f.GeschossName ?? ename, HoehenlageMm = hoehe }, $"{g.Kurz} · {ename}", f, fehler);
                    if (e is null) { Ende(); continue; }
                    geschosse[g].Add(e);
                }
            }
            else if (alt is null)
            {
                if (geschosse[g].Count == 1) e = geschosse[g][0]; else { fehler.Add($"{Texte.T("Typ_Geschoss")}: {Texte.T("Pruef_Pflicht")}"); Ende(); continue; }
            }
            if (e is not null) beruehrt.Add(e); else if (alt is not null) beruehrt.Add(geschosse[g].First(x => x.Id == alt.GeschossId));
            var hinweise = f.Hinweise.ToList();
            Bereich? b = null;
            if (!string.IsNullOrWhiteSpace(f.Bereich) && (b = bereiche[g].FirstOrDefault(x => Gleich(f.Bereich, x.Kurz) || Gleich(f.Bereich, x.Name))) is null)
            {
                b = Anlegen(new Bereich { Gebaeude = g, GebaeudeId = g.Id, Kurz = Kurz(f.Bereich, bereiche[g].Select(x => x.Kurz)), Name = f.Bereich.Trim() }, $"{g.Kurz} · {f.Bereich}", f, hinweise);
                if (b is not null) bereiche[g].Add(b);
            }
            Raumtyp? typ = null;
            if (!string.IsNullOrWhiteSpace(f.Raumtyp) && (typ = d.Projekt.Raumtypen.FirstOrDefault(x => Gleich(f.Raumtyp, x.Name))) is null) hinweise.Add($"{Texte.T("Typ_Raumtyp")} „{f.Raumtyp}“: {Texte.T("I_NichtUebernommen")}");

            if (alt is not null && !wahl.Bestehende) { raumzeilen.Add(new(wahl.Quelle, f.Zeile, Importart.Unveraendert, titel, [], null)); continue; }
            var r = alt is null ? new Raum { Gebaeude = g, GebaeudeId = g.Id, HoeheMm = wahl.HoeheMm } : (Raum)klon(alt);
            var einzeln = new List<string>();
            foreach (var (name, wert) in f.Felder)
            {
                var feld = Feld.Von(typeof(Raum), name);
                if (wert is null || Equals(feld.Lesen(r), wert) || alt is not null && name == nameof(Raum.Nummer) && alt == gleicheNummer) continue;
                var vorher = d.Werte.Text(feld, feld.Lesen(r)); feld.Schreiben(r, wert);
                if (name is not (nameof(Raum.Nummer) or nameof(Raum.Bezeichnung)) || alt is not null) einzeln.Add(alt is null ? $"{Texte.Feld(typeof(Raum), name)}: {Mit(d.Werte.Text(feld, wert), feld)}" : $"{Texte.Feld(typeof(Raum), name)}: {(vorher.Length > 0 ? vorher : "–")} → {Mit(d.Werte.Text(feld, wert), feld)}");
            }
            if (alt is null && r.Bezeichnung.Length == 0) r.Bezeichnung = r.Nutzungsart is { } na ? d.Werte.KatalogText("Nutzungsart", na) : Texte.T("Typ_Raum");
            if (f.Umriss is { } umriss && umriss != r.Umriss) { (r.Umriss, r.Lage) = (umriss, null); einzeln.Add($"{Texte.T("F_Umriss")}: ✓"); }
            if (f.Lage is { } lage && lage != r.Lage) { r.Lage = lage; if (alt is not null) einzeln.Add($"{Texte.T("F_Lage")}: ✓"); }
            // Aus dem eigenen Export zurückgelesen: Die Kennung folgt ohnehin aus der Id
            if (f.IfcId is { } id && id != r.IfcId && (alt is null || id != Ifc.Kennung("Raum", alt.Id))) { r.IfcId = id; if (alt is not null) einzeln.Add($"{Texte.T("F_IfcId")}: ✓"); }
            void Verweis(string art, Datensatz? neu, int? bisher, Action setzen) { if (neu is null || neu.Id > 0 && neu.Id == bisher) return; setzen(); einzeln.Add($"{Texte.T(art)}: {(neu switch { Geschoss x => x.Kurz, Bereich x => x.Name, Raumtyp x => x.Name, _ => "" })}"); }
            Verweis("Typ_Geschoss", e, alt?.GeschossId, () => (r.Geschoss, r.GeschossId) = (e, e!.Id)); Verweis("Typ_Bereich", b, alt?.BereichId, () => (r.Bereich, r.BereichId) = (b, b!.Id is 0 ? null : b.Id)); Verweis("Typ_Raumtyp", typ, alt?.RaumtypId, () => r.RaumtypId = typ!.Id);
            var pruef = Pruefung.Pruefen(r).Select(p => $"{Texte.Feld(typeof(Raum), p.Feld)}: {Texte.F(p.Schluessel, p.Werte)}").ToList();
            if (pruef.Count > 0) { fehler.AddRange(pruef); Ende(); continue; }
            if (alt is not null) { raumzeilen.Add(new(wahl.Quelle, f.Zeile, einzeln.Count > 0 ? Importart.Geaendert : Importart.Unveraendert, titel, [.. einzeln, .. hinweise], einzeln.Count > 0 ? r : null)); continue; }

            if (wahl.Waende)
            {
                var kanten = f.KantenMm.Select((laenge, i) => (Laenge: laenge, Nr: i + 1)).Where(k => k.Laenge >= 100).ToList();
                for (var i = 0; i < kanten.Count; i++) teile.Add(new(Texte.Art(typeof(Wand)), f.Zeile, Importart.Neu, $"{r.Nummer} · {i + 1}", [], new Wand { Raum = r, Nummer = $"{i + 1}", LaengeMm = kanten[i].Laenge, HoeheMm = r.HoeheMm, KanteNr = r.Umriss is null ? null : kanten[i].Nr }));
                if (kanten.Count > 0) einzeln.Add($"{Texte.T("Typen_Wand")}: {kanten.Count}");
            }
            if (wahl.Ausstattung) foreach (var (name, n) in f.Ausstattung) { teile.Add(new(Texte.Art(typeof(Ausstattung)), f.Zeile, Importart.Neu, $"{r.Nummer} · {name}", [], new Ausstattung { Raum = r, Bezeichnung = name.Length > 100 ? name[..100] : name, Anzahl = n })); einzeln.Add($"{name}: {n}"); }
            raumzeilen.Add(new(wahl.Quelle, f.Zeile, Importart.Neu, $"{r.Nummer} {r.Bezeichnung}", [.. einzeln, .. hinweise], r));
        }
        var ids = beruehrt.Where(x => x.Id > 0).Select(x => x.Id).ToHashSet();
        var fehlend = d.Raeume.Where(r => ids.Contains(r.GeschossId) && !gefunden.Contains(r.Id)).Select(r => $"{r.Nummer} {r.Bezeichnung}").ToList();
        return new([.. struktur.OrderBy(z => z.Satz is Gebaeude ? 0 : 1), .. raumzeilen, .. teile], fehlend);
    }
    private static string Mit(string wert, Feld f) => f.Angaben.Einheit is { } e ? $"{wert} {e}" : wert;
}

/// <summary>Eine Tabelle aus Excel oder CSV. Zellen sind string, double, DateTime oder bool.</summary>
public sealed record Fremdtabelle(string Name, IReadOnlyList<object?[]> Zeilen)
{
    /// <summary>Vermutete Kopfzeile: die erste Zeile mit den meisten Texten unter den ersten 20.</summary>
    public int Kopfzeile => Enumerable.Range(0, Math.Min(20, Zeilen.Count)).OrderByDescending(i => Zeilen[i].Count(z => z is string { Length: > 0 and < 60 })).ThenBy(i => i).FirstOrDefault();
    public int Spalten => Zeilen.Count == 0 ? 0 : Zeilen.Max(z => z.Length);
}

/// <summary>Raumlisten beliebiger Herkunft: Der Nutzer ordnet die Spalten zu, das Programm schlägt nur vor.</summary>
public static class Fremdliste
{
    public const string Gebaeude = "Gebaeude", Geschoss = "Geschoss", Bereich = "Bereich", Raumtyp = "Raumtyp";

    public static List<Fremdtabelle> Lesen(byte[] datei, string name)
    {
        if (Path.GetExtension(name).ToLowerInvariant() is ".csv" or ".txt") return [Csv(datei, Path.GetFileNameWithoutExtension(name))];
        XLWorkbook wb;
        try { wb = new XLWorkbook(new MemoryStream(datei)); } catch (Exception) { throw new InvalidDataException("I_DateiUngueltig"); }
        using (wb)
            return [.. wb.Worksheets.Where(w => w.Visibility == XLWorksheetVisibility.Visible && w.LastCellUsed() is not null).Select(w =>
            {
                var (h, b) = (Math.Min(20001, w.LastRowUsed()!.RowNumber()), Math.Min(200, w.LastColumnUsed()!.ColumnNumber()));
                return new Fremdtabelle(w.Name, [.. Enumerable.Range(1, h).Select(z => Enumerable.Range(1, b).Select(s => Import.Inhalt(w.Cell(z, s))).ToArray())]);
            })];
    }

    private static Fremdtabelle Csv(byte[] datei, string name)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance); string text;
        if (datei is [0xFF, 0xFE, ..]) text = Encoding.Unicode.GetString(datei, 2, datei.Length - 2);
        else try { text = new UTF8Encoding(false, true).GetString(datei).TrimStart('\ufeff'); } catch (DecoderFallbackException) { text = Encoding.GetEncoding(1252).GetString(datei); }
        if (text.Contains('\0')) throw new InvalidDataException("I_DateiUngueltig");
        var probe = string.Join('\n', text.Split('\n').Take(10)); var trenner = new[] { ';', '\t', ',', '|' }.OrderByDescending(c => probe.Count(x => x == c)).First();
        var zeilen = new List<object?[]>(); var z = new List<object?>(); var w = new StringBuilder(); var inAnf = false;
        void Zelle() { z.Add(w.ToString().Trim() is { Length: > 0 } t ? t : null); w.Clear(); }
        void Zeile() { Zelle(); if (z.Any(x => x is not null)) zeilen.Add([.. z]); z.Clear(); }
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (inAnf) { if (c != '"') w.Append(c); else if (i + 1 < text.Length && text[i + 1] == '"') { w.Append('"'); i++; } else inAnf = false; }
            else if (c == '"' && w.ToString().Trim().Length == 0) { w.Clear(); inAnf = true; }
            else if (c == trenner) Zelle(); else if (c == '\n') Zeile(); else if (c != '\r') w.Append(c);
        }
        Zeile(); return new(name, zeilen);
    }

    /// <summary>Mögliche Ziele einer Spalte: Zuordnung und alle Raumfelder.</summary>
    public static IEnumerable<(string Schluessel, string Titel)> Ziele() =>
        new[] { Gebaeude, Geschoss, Bereich, Raumtyp }.Select(s => (s, Texte.T("Typ_" + s))).Concat(Feld.Von<Raum>().Select(f => (f.Name, Texte.Feld(typeof(Raum), f.Name) + (f.Angaben.Einheit is { } e ? $" [{e}]" : ""))));

    private static readonly (string Ziel, string[] Woerter)[] Synonyme =
    [
        (nameof(Raum.Nummer), ["raumnr", "raumnummer", "nr", "nummer", "raumcode", "raumid", "roomno", "roomnumber", "number", "room", "raum", "numero", "nsala", "numerodesala", "nlocal", "numerodulocal"]),
        (nameof(Raum.Bezeichnung), ["raumname", "raumbezeichnung", "bezeichnung", "name", "roomname", "description", "nombre", "denominacion", "nom", "designation"]),
        (nameof(Raum.Flaeche), ["flaeche", "raumflaeche", "nettoflaeche", "nrf", "nf", "nuf", "nettoraumflaeche", "area", "netarea", "roomarea", "superficie", "surface", "groesse", "m2", "qm"]),
        (nameof(Raum.HoeheMm), ["hoehe", "raumhoehe", "lichtehoehe", "lh", "height", "ceilingheight", "roomheight", "altura", "hauteur"]),
        (nameof(Raum.Nutzungsart), ["nutzung", "nutzungsart", "raumnutzung", "use", "usage", "function", "uso", "utilisation"]),
        (nameof(Raum.Flaechenart), ["flaechenart", "din277"]), (nameof(Raum.Bemerkung), ["bemerkung", "bemerkungen", "notiz", "anmerkung", "remarks", "comment", "notes", "observaciones", "remarques"]),
        (nameof(Raum.Bodenaufbau), ["bodenaufbau"]), (Gebaeude, ["gebaeude", "haus", "bauteil", "building", "edificio", "batiment"]), (Geschoss, ["geschoss", "etage", "ebene", "stockwerk", "floor", "storey", "level", "planta", "piso", "niveau"]),
        (Bereich, ["bereich", "abteilung", "zone", "department", "area2", "zona", "service"]), (Raumtyp, ["raumtyp", "raumart", "roomtype", "tipodesala", "typedelocal"])
    ];
    private static string Einfach(string t) => Regex.Replace(string.Concat(t.ToLowerInvariant().Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss").Replace("²", "2").Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)), "[^a-z0-9]", "");
    private static string OhneEinheit(string t) => Regex.Replace(t, @"[\[(].*?[\])]|\bin\s+(m²|m2|qm|mm|cm|m)\b", " ");

    /// <summary>Vorschlag je Spalte (null = nicht übernehmen). Jedes Ziel höchstens einmal.</summary>
    public static string?[] Vorschlag(Fremdtabelle t, int kopfzeile)
    {
        var l = new string?[t.Spalten]; if (t.Zeilen.Count <= kopfzeile) return l;
        var kopf = Enumerable.Range(0, t.Spalten).Select(i => i < t.Zeilen[kopfzeile].Length && t.Zeilen[kopfzeile][i] is string s ? Einfach(OhneEinheit(s)) : "").ToArray();
        void Setzen(Func<string, string, bool> passt)
        {
            foreach (var (ziel, woerter) in Synonyme) foreach (var w in woerter) if (!l.Contains(ziel)) { var i = Array.FindIndex(kopf, k => k.Length > 0 && passt(k, w)); if (i >= 0 && l[i] is null) l[i] = ziel; }
        }
        // Zuerst die eigenen Feldnamen in allen Sprachen, dann übliche Bezeichnungen, zuletzt Wortanfänge
        foreach (var f in Feld.Von<Raum>()) if (!l.Contains(f.Name)) { var namen = Texte.Sprachen.SelectMany(s => new[] { $"F_Raum_{f.Name}", $"F_{f.Name}" }.Select(k => Einfach(Texte.In(k, s)))).ToHashSet(); var i = Array.FindIndex(kopf, k => k.Length > 3 && namen.Contains(k)); if (i >= 0 && l[i] is null) l[i] = f.Name; }
        Setzen((k, w) => k == w); Setzen((k, w) => w.Length > 4 && k.StartsWith(w, StringComparison.Ordinal));
        return l;
    }

    public static List<Fundraum> Raeume(Fremdtabelle t, int kopfzeile, IReadOnlyList<string?> zuordnung, Werte werte)
    {
        var l = new List<Fundraum>();
        for (var i = kopfzeile + 1; i < t.Zeilen.Count; i++)
        {
            var z = t.Zeilen[i]; var f = new Fundraum { Zeile = i + 1 }; var etwas = false;
            for (var s = 0; s < Math.Min(z.Length, zuordnung.Count); s++)
            {
                if (zuordnung[s] is not { } ziel || z[s] is null or "") continue;
                etwas = true; var text = z[s] is double n ? n.ToString("0.############", CultureInfo.CurrentCulture) : Convert.ToString(z[s], CultureInfo.CurrentCulture)!.Trim();
                switch (ziel) { case Gebaeude: f.Gebaeude = text; continue; case Geschoss: f.Geschoss = text; continue; case Bereich: f.Bereich = text; continue; case Raumtyp: f.Raumtyp = text; continue; }
                var feld = Feld.Von(typeof(Raum), ziel); var wert = z[s];
                if (feld.IstZahl)
                {
                    if (wert is string st) { var ohne = Regex.Replace(st, @"\s*(m²|m2|m³|qm|mm|cm|m|%|°C|kN/m²|dB|lx|W)\s*$", "", RegexOptions.IgnoreCase); wert = Werte.Lesen(typeof(decimal), ohne, out var dz) && dz is decimal m ? (double)m : st; }
                    // Längen stehen in fremden Listen oft in Metern: 2,85 statt 2850
                    if (feld.Angaben.Einheit == "mm" && wert is double w && (Regex.IsMatch(kopf(s), @"\[m\]|\(m\)|\bin m\b") || w is > 0 and < 20 && (feld.Name == nameof(Raum.HoeheMm) || w != Math.Truncate(w)))) wert = Math.Round(w * 1000);
                }
                else if (feld.Typ == typeof(string) && feld.Angaben.Katalog is null) wert = text;
                if (Import.Wert(feld, wert, werte, out var ergebnis)) f.Felder[ziel] = ergebnis;
                else f.Hinweise.Add($"{Texte.Feld(typeof(Raum), ziel)} „{text}“: {Texte.T("I_NichtUebernommen")}");
            }
            // Summen- und Zwischenzeilen haben keine Raumnummer
            if (etwas && (f.Nummer.Length > 0 || f.Bezeichnung.Length > 0)) l.Add(f);
        }
        return l;
        string kopf(int s) => s < t.Zeilen[kopfzeile].Length ? t.Zeilen[kopfzeile][s] as string ?? "" : "";
    }
}

/// <summary>Räume aus einem DXF-Plan: geschlossene Umrisse und die Texte darin.</summary>
public static partial class Planraeume
{
    public sealed record Wahl(string Umrisslayer, double EinheitMm, string? Nummernlayer = null, string? Namenslayer = null);

    /// <summary>Layer mit Umrissen, die Texte enthalten, zuerst: Dort stecken wahrscheinlich die Räume.</summary>
    public static List<(string Layer, int Umrisse, int MitText)> Layer(Dxfplan p) =>
        [.. p.Umrisse.GroupBy(u => u.Layer).Select(g => (g.Key, g.Count(), g.Count(u => p.Texte.Any(t => u.Enthaelt(t.Ort))))).OrderByDescending(x => x.Item3 * 1000 / x.Item2).ThenByDescending(x => x.Item3)];

    /// <summary>Einheit der Zeichnung, notfalls aus der typischen Raumgröße geschätzt.</summary>
    public static double Einheit(Dxfplan p, string layer)
    {
        if (p.EinheitMm is { } e) return e;
        var l = p.Umrisse.Where(u => u.Layer == layer).Select(u => Math.Sqrt(u.Flaeche)).Order().ToList(); if (l.Count == 0) return 1000;
        return l[l.Count / 2] switch { > 900 => 1, > 60 => 10, _ => 1000 };
    }

    public static List<Fundraum> Raeume(Dxfplan p, Wahl w, Geschoss e, Gebaeude g)
    {
        var umrisse = p.Umrisse.Where(u => u.Layer == w.Umrisslayer).OrderBy(u => u.Flaeche).ToList(); var texte = umrisse.ToDictionary(u => u, _ => new List<Beschriftung>());
        foreach (var t in p.Texte) if (umrisse.FirstOrDefault(u => u.Enthaelt(t.Ort)) is { } u) texte[u].Add(t); // bei ineinander liegenden Umrissen gilt der kleinste
        var l = new List<Fundraum>(); var n = 0;
        foreach (var u in umrisse)
        {
            var hier = texte[u].Where(t => !Masstext().IsMatch(t.Text)).OrderByDescending(t => t.Ort.Y).ToList();
            var innen = umrisse.Any(a => a != u && a.Flaeche > u.Flaeche && u.Punkte.All(a.Enthaelt));
            if (hier.Count == 0 && innen) continue; // Stütze oder Schacht im Raum
            var nummer = hier.FirstOrDefault(t => t.Merkmal is { } m && Nummernmerkmal().IsMatch(m)) ?? hier.FirstOrDefault(t => (w.Nummernlayer is null || t.Layer == w.Nummernlayer) && Nummerntext().IsMatch(t.Text)) ?? (w.Nummernlayer is null ? null : hier.FirstOrDefault(t => t.Layer == w.Nummernlayer));
            var name = hier.FirstOrDefault(t => t != nummer && t.Merkmal is { } m && Namensmerkmal().IsMatch(m)) ?? hier.FirstOrDefault(t => t != nummer && (w.Namenslayer is null || t.Layer == w.Namenslayer) && t.Text.Any(char.IsLetter));
            var f = new Fundraum { Zeile = ++n, Gebaeude = g.Kurz, Geschoss = e.Kurz, KantenMm = [.. u.Kanten().Select(k => (int)Math.Round(k * w.EinheitMm))], Umriss = Grundriss.Schreiben(u.Ecken(w.EinheitMm)) };
            if (nummer is not null) f.Felder[nameof(Raum.Nummer)] = nummer.Text; if (name is not null) f.Felder[nameof(Raum.Bezeichnung)] = name.Text.Length > 100 ? name.Text[..100] : name.Text;
            f.Felder[nameof(Raum.Flaeche)] = Math.Round((decimal)(u.Flaeche * w.EinheitMm * w.EinheitMm / 1e6), 2);
            l.Add(f);
        }
        return [.. l.OrderBy(f => f.Nummer, Nummern.Natuerlich)];
    }

    [GeneratedRegex(@"^\W*(NRF|NF|NUF|A|F|LH|RH|U|H|OK\w*|UK\w*|UMFANG|FLÄCHE|HÖHE)?\s*[:=]?\s*[+±-]?\d+([.,]\d+)?\s*(m²|m2|qm|m|mm|cm)\W*$", RegexOptions.IgnoreCase)] private static partial Regex Masstext();
    [GeneratedRegex(@"^(?=.*\d)[\p{L}\d][\p{L}\d._/ -]{0,19}$")] private static partial Regex Nummerntext();
    [GeneratedRegex(@"(^NR$|NUM|_NR|RAUMNR|ROOM_?NO|CODE)", RegexOptions.IgnoreCase)] private static partial Regex Nummernmerkmal();
    [GeneratedRegex(@"(NAME|BEZ|NUTZ|DESC)", RegexOptions.IgnoreCase)] private static partial Regex Namensmerkmal();
}
