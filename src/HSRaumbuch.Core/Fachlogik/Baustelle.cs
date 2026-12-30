using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Fachlogik;

/// <summary>Eine Zeile der Checkliste: gespeichertes Ergebnis oder noch offener Punkt der Vorlage.</summary>
public sealed record Pruefzeile(string Schluessel, string Text, Pruefergebnis? Ergebnis);

/// <summary>Zeitraum und Fortschritt eines Gewerks. Ausgeführt zählt abgenommene Räume mit.</summary>
public sealed record Terminzeile(string Gewerk, DateOnly? Beginn, DateOnly? Ende, int Raeume, int Ausgefuehrt, int Abgenommen, int OhneTermin, int Verzug);

/// <summary>Filter der Mängelliste, gleich für Anzeige und Ausgabe. Leer = alle.</summary>
public sealed record Mangelfilter(string? Gebaeude = null, string? Gewerk = null, string? Firma = null, string? Status = null, string? Raum = null)
{
    /// <summary>„Unerledigt“ = offen oder behoben gemeldet, aber noch nicht geprüft.</summary>
    public const string Unerledigt = "Unerledigt";
    private static bool Gleich(string? filter, string? wert) => string.IsNullOrEmpty(filter) || filter == wert;
    public bool Passt(Mangel m, Raum r) => Gleich(Gebaeude, r.Gebaeude?.Kurz) && Gleich(Gewerk, m.Gewerk) && Gleich(Firma, m.Firma) && Gleich(Raum, r.Id.ToString(System.Globalization.CultureInfo.InvariantCulture))
        && (Status == Unerledigt ? m.Status != Mangelstatus.Geprueft : Gleich(Status, m.Status.ToString()));
}

public static class Baustelle
{
    public const string Mauerwerk = "Mauerwerk", Trockenbau = "Trockenbau", Estrich = "Estrich", Bodenbelag = "Bodenbelag", Maler = "Maler", Decken = "Decken", Fensterbau = "Fenster", Tueren = "Türen",
        Heizung = "Heizung", Lueftung = "Lüftung", Sanitaer = "Sanitär", Elektro = "Elektro", It = "IT", Brandmeldetechnik = "Brandmeldetechnik", Ausstattung = "Ausstattung";

    /// <summary>Gewerke, die nach den erfassten Bauteilen in diesem Raum vorkommen. Nur ein Vorschlag, entscheiden muss der Nutzer.</summary>
    public static List<string> Vorschlag(Raum r)
    {
        var l = new List<string>();
        void Wenn(bool b, string gewerk) { if (b) l.Add(gewerk); }
        bool Kern(string k) => r.Waende.Any(w => w.Aufbau?.StartsWith($"WA {k} ", StringComparison.OrdinalIgnoreCase) == true);
        Wenn(Kern("M"), Mauerwerk); Wenn(Kern("T"), Trockenbau);
        Wenn(r.Bodenaufbau is not null, Estrich); Wenn(r.Bodenaufbau is not null, Bodenbelag);
        Wenn(r.Deckenaufbau is not null, Decken); Wenn(r.Waende.Count > 0, Maler);
        Wenn(r.Waende.Any(w => w.Fenster.Count > 0), Fensterbau); Wenn(r.Waende.Any(w => w.Tuerseiten.Count > 0), Tueren);
        Wenn(r.Waende.Any(w => w.Heizkoerper.Count > 0), Heizung);
        Wenn(r.Zuluft > 0 || r.Abluft > 0 || r.ZuluftAuslassAnzahl > 0 || r.AbluftAuslassAnzahl > 0, Lueftung);
        Wenn(r.Entwaesserungen.Count + r.Entnahmestellen.Count > 0 || r.Waende.Any(w => w.Sanitaerobjekte.Count + w.Medienanschluesse.Count > 0), Sanitaer);
        Wenn(r.Leuchten.Count + r.Elektroanschluesse.Count > 0, Elektro); Wenn(r.Datenanschluesse.Count > 0 || r.Wlan == true, It);
        Wenn(r.Brandmelder.Count > 0, Brandmeldetechnik); Wenn(r.Ausstattungen.Count > 0, Ausstattung);
        return l;
    }

    /// <summary>Aktive Prüfpunkte der Vorlage; schon beantwortete stehen mit dem damaligen Wortlaut da, auch wenn die Vorlage sich geändert hat.</summary>
    public static List<Pruefzeile> Checkliste(Raum r, string gewerk, Werte werte)
    {
        var da = r.Pruefergebnisse.Where(p => p.Gewerk == gewerk).ToDictionary(p => p.Pruefpunkt);
        var abgenommen = r.Staende.Any(s => s.Gewerk == gewerk && s.Stand == Baustand.Abgenommen);
        var vorlage = werte.Pruefpunkte(gewerk).ToList();
        var l = vorlage.Where(v => da.ContainsKey(v.Schluessel) || !abgenommen) // neue Vorlagenpunkte gelten nicht rückwirkend
            .Select(v => da.GetValueOrDefault(v.Schluessel) is { } e ? new Pruefzeile(v.Schluessel, e.Text(Texte.Sprache), e) : new(v.Schluessel, v.Text(Texte.Sprache), null)).ToList();
        l.AddRange(da.Values.Where(e => vorlage.All(v => v.Schluessel != e.Pruefpunkt)).OrderBy(e => e.Id).Select(e => new Pruefzeile(e.Pruefpunkt, e.Text(Texte.Sprache), e)));
        return l;
    }

    /// <summary>Der geplante Zeitraum ist abgelaufen, die Ausführung aber noch nicht gemeldet.</summary>
    public static bool Verzug(Raumstand s, DateOnly heute) => s.Stand == Baustand.Geplant && s.SollEnde < heute;

    /// <summary>Je Gewerk der Zeitraum über alle Räume und der Fortschritt, geordnet nach Beginn.</summary>
    public static List<Terminzeile> Termine(IReadOnlyList<Raum> raeume, Werte werte, DateOnly heute) => [.. Vorkommend(raeume, werte).Select(g =>
        {
            var l = raeume.SelectMany(r => r.Staende).Where(s => s.Gewerk == g).ToList();
            return new Terminzeile(g, l.Min(s => s.SollBeginn ?? s.SollEnde), l.Max(s => s.SollEnde ?? s.SollBeginn), l.Count, l.Count(s => s.Stand != Baustand.Geplant), l.Count(s => s.Stand == Baustand.Abgenommen), l.Count(s => s.SollBeginn is null && s.SollEnde is null), l.Count(s => Verzug(s, heute)));
        }).OrderBy(z => z.Beginn is null).ThenBy(z => z.Beginn)];

    public static List<Auswertung> Terminliste(Projektdaten d, DateOnly heute) =>
    [
        new(Texte.T("U_Termine"), [Texte.T("F_Gewerk"), Texte.T("F_SollBeginn"), Texte.T("F_SollEnde"), Texte.T("Typen_Raum"), Texte.T("E_Baustand_Ausgefuehrt"), Texte.T("E_Baustand_Abgenommen"), Texte.T("U_OhneTermin"), Texte.T("U_ImVerzug")],
            [.. Termine(d.Raeume, d.Werte, heute).Select(z => new object?[] { d.Werte.KatalogText("Gewerk", z.Gewerk), z.Beginn, z.Ende, z.Raeume, z.Ausgefuehrt, z.Abgenommen, z.OhneTermin, z.Verzug })]),
        new(Texte.T("Typen_Raum"), [Texte.T("Typ_Gebaeude"), Texte.T("Typ_Geschoss"), Texte.T("Typ_Raum"), Texte.T("F_Bezeichnung"), Texte.T("F_Gewerk"), Texte.T("F_SollBeginn"), Texte.T("F_SollEnde"), Texte.T("F_Stand"), Texte.T("U_ImVerzug")],
            [.. d.Raeume.SelectMany(r => r.Staende.Select(s => new object?[] { r.Gebaeude?.Kurz, r.Geschoss?.Kurz, r.Nummer, r.Bezeichnung, d.Werte.KatalogText("Gewerk", s.Gewerk), s.SollBeginn, s.SollEnde, Texte.Wert(s.Stand), Verzug(s, heute) }))])
    ];

    public static bool Verhindert(Mangel m) => m.Wesentlich && m.Status != Mangelstatus.Geprueft;
    public static bool Ueberfaellig(Mangel m, DateOnly heute) => m.Status == Mangelstatus.Offen && m.Frist < heute;

    public static IEnumerable<(Mangel Mangel, Raum Raum)> Maengel(Projektdaten d, Mangelfilter f) =>
        d.Raeume.SelectMany(r => r.Maengel.Where(m => f.Passt(m, r)).Select(m => (m, r))).OrderBy(x => x.m.Nummer);

    public static Auswertung Maengelliste(Projektdaten d, Mangelfilter f) => new(Texte.Mehrzahl(typeof(Mangel)),
        [Texte.T("U_Nr"), Texte.T("Typ_Gebaeude"), Texte.T("Typ_Raum"), Texte.T("F_Gewerk"), Texte.T("F_Beschreibung"), Texte.T("F_Wesentlich"), Texte.T("F_Firma"), Texte.T("F_Frist"), Texte.T("F_Status")],
        [.. Maengel(d, f).Select(x => new object?[] { x.Mangel.Nummer, x.Raum.Gebaeude?.Kurz, $"{x.Raum.Nummer} {x.Raum.Bezeichnung}", d.Werte.KatalogText("Gewerk", x.Mangel.Gewerk), x.Mangel.Beschreibung, x.Mangel.Wesentlich, x.Mangel.Firma, x.Mangel.Frist, Texte.Wert(x.Mangel.Status) })]);

    /// <summary>Räume × Gewerke mit dem Stand als Text.</summary>
    public static Auswertung Uebersicht(Projektdaten d)
    {
        var gewerke = Vorkommend(d.Raeume, d.Werte);
        return new(Texte.T("U_Bauablauf"), [Texte.T("Typ_Gebaeude"), Texte.T("Typ_Raum"), Texte.T("F_Bezeichnung"), .. gewerke.Select(g => d.Werte.KatalogText("Gewerk", g)), Texte.T("U_OffeneMaengel")],
            [.. d.Raeume.Select(r => (object?[])[r.Gebaeude?.Kurz, r.Nummer, r.Bezeichnung, .. gewerke.Select(g => r.Staende.FirstOrDefault(s => s.Gewerk == g) is { } s ? Texte.Wert(s.Stand) : null), r.Maengel.Count(m => m.Status != Mangelstatus.Geprueft)])]);
    }

    /// <summary>Gewerke, die in den Räumen vorkommen, in Katalogreihenfolge (stillgelegte am Ende).</summary>
    public static List<string> Vorkommend(IEnumerable<Raum> raeume, Werte werte)
    {
        var da = raeume.SelectMany(r => r.Staende).Select(s => s.Gewerk).ToHashSet();
        var folge = werte.Auswahl("Gewerk").Select(k => k.Schluessel).ToList();
        return [.. folge.Where(da.Contains), .. da.Except(folge).Order(StringComparer.CurrentCulture)];
    }
}
