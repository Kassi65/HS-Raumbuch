using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Fachlogik;

/// <summary>Alles, was Listen und Ausgaben eines Projekts brauchen.</summary>
public sealed record Projektdaten(Projekt Projekt, IReadOnlyList<Raum> Raeume, IReadOnlyList<Tuer> Tueren, Werte Werte, bool Kosten = false)
{
    public Abzugsregel Abzug => Abzugsregel.Von(Projekt);
    /// <summary>Raumeinheiten, deren gemeinsame Ausstattung mitzählt. Bei einer Auswahl einzelner Räume oder Geschosse ist sie leer, sonst stünde sie mehrfach da.</summary>
    public IReadOnlyList<Raumeinheit> Einheiten { get; init; } = [.. Projekt.Gebaeude.SelectMany(g => g.Raumeinheiten)];

    private (IReadOnlyList<Raum> Fuer, Dictionary<int, string> Werte)? _kennungen;
    /// <summary>GlobalId je Raum-Id, wie sie auch in IFC-Dateien steht.</summary>
    public IReadOnlyDictionary<int, string> Raumkennungen
    {
        // „with“ übernimmt das Feld auch bei anderer Raumauswahl
        get { if (_kennungen is not { } k || !ReferenceEquals(k.Fuer, Raeume)) _kennungen = k = (Raeume, Kennungen.Raeume(Raeume)); return k.Werte; }
    }
}

public sealed record Zeile(Datensatz Satz, Raum? Raum, Wand? Wand);

public sealed class Spalte(string schluessel, Func<string> titel, Func<Zeile, Projektdaten, object?> lesen, Feld? feld = null, string? einheit = null, int nachkomma = 2, bool zahl = false, bool berechnet = false)
{
    public string Schluessel { get; } = schluessel;
    public string Titel => titel();
    public string TitelMitEinheit => Einheit is null ? Titel : $"{Titel} [{Einheit}]";
    public Feld? Feld { get; } = feld;
    public string? Einheit { get; } = feld?.Angaben.Einheit ?? einheit;
    public int Nachkomma { get; } = feld?.Angaben.Nachkomma ?? nachkomma;
    public bool IstZahl { get; } = feld?.IstZahl ?? zahl;
    public bool Berechnet { get; } = berechnet;
    public object? Lesen(Zeile z, Projektdaten d) => lesen(z, d);
    public string Text(Zeile z, Projektdaten d) => d.Werte.Text(Lesen(z, d), Feld?.Angaben.Katalog, Nachkomma);
}

/// <summary>Filter und Sortierung einer Liste; dieselbe Auswahl gilt für Anzeige und Ausgabe.</summary>
public sealed class Listenauswahl
{
    public string? Suche { get; set; }
    public Dictionary<string, string> Filter { get; set; } = [];
    public List<string> Spalten { get; set; } = [];
    public string? Sortierung { get; set; }
    public bool Absteigend { get; set; }
}

/// <summary>Eine Fachliste über alle Räume. Die Spalten folgen aus den Feldangaben des Datentyps.</summary>
public sealed class Liste
{
    /// <summary>Spalte der Raumliste, nur zum Lesen: Die Kennung setzt allein der IFC-Import.</summary>
    public const string GlobalId = "GlobalId";
    private readonly Func<Projektdaten, IEnumerable<Zeile>> _zeilen;
    private readonly string[] _standard;
    public Type Typ { get; }
    public string Name => Typ.Name;
    public string Titel => Texte.Mehrzahl(Typ);
    public IReadOnlyList<Spalte> Spalten { get; }
    public IEnumerable<Spalte> Standard => _standard.Select(s => Spalten.First(x => x.Schluessel == s));
    public bool HatWand { get; }
    /// <summary>Daten des Projekts statt einzelner Räume (z. B. Bedarf, Preise). Solche Listen haben keine Raumspalten.</summary>
    public bool Projektliste { get; private init; }
    /// <summary>Nur mit Kostenrecht.</summary>
    public bool Kostenliste { get; private init; }
    /// <summary>In der Excel-Vorlage enthalten.</summary>
    public bool Importierbar { get; private set; } = true;
    private static Liste OhneImport(Liste l) { l.Importierbar = false; return l; }

    /// <summary>Liste ohne Raumbezug: Zuordnungsspalten werden angegeben statt abgeleitet.</summary>
    private Liste(Type typ, Func<Projektdaten, IEnumerable<Datensatz>> saetze, Spalte[] zuordnung, string[] standard, params Spalte[] berechnet)
    {
        Typ = typ; _zeilen = d => saetze(d).Select(s => new Zeile(s, null, null)); Projektliste = true;
        Spalten = [.. zuordnung, .. Fachspalten(typ), .. berechnet];
        _standard = standard;
    }

    private static IEnumerable<Spalte> Fachspalten(Type typ) => Feld.Von(typ).Select(f => new Spalte(f.Name, () => Texte.Feld(typ, f.Name), (z, _) => f.Lesen(z.Satz), f));

    private Liste(Type typ, Func<Projektdaten, IEnumerable<Zeile>> zeilen, string[] standard, params Spalte[] berechnet)
    {
        Typ = typ; _zeilen = zeilen;
        HatWand = typeof(IWandteil).IsAssignableFrom(typ);
        List<Spalte> s = [new("Gebaeude", () => Texte.T("Typ_Gebaeude"), (z, _) => (z.Raum?.Gebaeude ?? EinheitVon(z.Satz)?.Gebaeude ?? (z.Satz as Tuer ?? (z.Satz as Wartung)?.Tuer)?.Gebaeude)?.Kurz)];
        string[] ort = ["Gebaeude"];
        if (typ == typeof(Tuer)) { s.Add(new("Raeume", () => Texte.T("Typen_Raum"), (z, _) => string.Join(" ↔ ", ((Tuer)z.Satz).Seiten.Select(x => x.Wand?.Raum?.Nummer)))); ort = ["Gebaeude", "Raeume"]; }
        else
        {
            s.Add(new("Geschoss", () => Texte.T("Typ_Geschoss"), (z, _) => z.Raum?.Geschoss?.Kurz));
            s.Add(new("Bereich", () => Texte.T("Typ_Bereich"), (z, _) => z.Raum?.Bereich?.Name));
            // Bei Ausstattung und Wartung nur die unmittelbare Zuordnung, nicht die des Raums: Die Vorlage soll beides unterscheiden
            if (typ == typeof(Raum) || typ == typeof(Ausstattung) || typ == typeof(Wartung)) s.Add(new("Raumeinheit", () => Texte.T("Typ_Raumeinheit"), (z, _) => (z.Satz is Raum r ? r.Raumeinheit : EinheitVon(z.Satz))?.Kurz));
            if (typ == typeof(Raum)) { s.Add(new("Raumtyp", () => Texte.T("Typ_Raumtyp"), (z, _) => z.Raum?.Raumtyp?.Name)); s.Add(new(GlobalId, () => Texte.T("A_GlobalId"), (z, d) => d.Raumkennungen.GetValueOrDefault(z.Satz.Id))); ort = ["Gebaeude", "Geschoss"]; }
            else
            {
                s.Add(new("RaumNummer", () => Texte.T("F_Raum_Nummer"), (z, _) => z.Raum?.Nummer));
                s.Add(new("RaumBezeichnung", () => Texte.T("Typ_Raum"), (z, _) => z.Raum?.Bezeichnung));
                ort = typ == typeof(Ausstattung) || typ == typeof(Wartung) ? ["Gebaeude", "Raumeinheit", "RaumNummer", "RaumBezeichnung"] : ["Gebaeude", "RaumNummer", "RaumBezeichnung"];
            }
            if (HatWand) { s.Add(new("Wand", () => Texte.T("Typ_Wand"), (z, _) => z.Wand?.Nummer)); ort = [.. ort, "Wand"]; }
            if (typ == typeof(Tuerseite)) s.Add(new("Tuer", () => Texte.T("Typ_Tuer"), (z, _) => ((Tuerseite)z.Satz).Tuer?.Nummer));
            if (typ == typeof(Wartung))
            {
                s.Add(new("Bauteilart", () => Texte.T("A_Bauteilart"), (z, _) => Texte.Art(((Wartung)z.Satz).Bauteilart)));
                s.Add(new("Bauteil", () => Texte.T("A_Bauteil"), (z, d) => Fristen.Name(((Wartung)z.Satz).Bauteil, d.Werte)));
            }
        }
        s.AddRange(Fachspalten(typ));
        s.AddRange(berechnet);
        Spalten = s; _standard = [.. ort, .. standard];
    }

    private static Raumeinheit? EinheitVon(Datensatz s) => (s as Ausstattung ?? (s as Wartung)?.Ausstattung)?.Raumeinheit;

    public IEnumerable<Zeile> Zeilen(Projektdaten d) => _zeilen(d);

    /// <summary>Spalten, die der Nutzer sehen darf, dazu die eigenen Merkmale des Projekts.</summary>
    public IEnumerable<Spalte> SpaltenFuer(Projektdaten d) => Spalten.Where(s => d.Kosten || s.Feld?.Angaben.Kosten != true)
        .Concat(Eigenmerkmale.Felder(d.Projekt, Typ).Select(f => new Spalte(f.Name, () => f.Titel(Typ), (z, _) => f.Lesen(z.Satz), f)));

    public IReadOnlyList<Spalte> GewaehlteSpalten(Listenauswahl a, Projektdaten d)
    {
        var da = SpaltenFuer(d).ToList();
        var g = a.Spalten.Select(n => da.FirstOrDefault(s => s.Schluessel == n)).OfType<Spalte>().Distinct().ToList();
        return g.Count > 0 ? g : [.. Standard.Where(da.Contains)];
    }

    public List<Zeile> Zeilen(Projektdaten d, Listenauswahl a)
    {
        var q = Zeilen(d); var alle = SpaltenFuer(d).ToList();
        foreach (var (name, text) in a.Filter)
            if (!string.IsNullOrWhiteSpace(text) && alle.FirstOrDefault(s => s.Schluessel == name) is { } sp)
                q = q.Where(z => sp.Text(z, d).Contains(text.Trim(), StringComparison.CurrentCultureIgnoreCase));
        if (!string.IsNullOrWhiteSpace(a.Suche))
        {
            var sichtbar = GewaehlteSpalten(a, d);
            q = q.Where(z => sichtbar.Any(s => s.Text(z, d).Contains(a.Suche.Trim(), StringComparison.CurrentCultureIgnoreCase)));
        }
        if (alle.FirstOrDefault(s => s.Schluessel == a.Sortierung) is { } sort)
        {
            IComparer<object?> v = Comparer<object?>.Create((x, y) => (x, y) switch
            {
                (null, null) => 0, (null, _) => -1, (_, null) => 1,
                (string or bool or Enum, _) or (_, string or bool or Enum) => Nummern.Natuerlich.Compare(d.Werte.Text(x, sort.Feld?.Angaben.Katalog), d.Werte.Text(y, sort.Feld?.Angaben.Katalog)),
                _ => ((IComparable)x).CompareTo(y)
            });
            q = a.Absteigend ? q.OrderByDescending(z => sort.Lesen(z, d), v) : q.OrderBy(z => sort.Lesen(z, d), v);
        }
        return [.. q];
    }

    private static Spalte B(string name, Func<Zeile, Projektdaten, object?> lesen, string? einheit, int nachkomma = 2) =>
        new("B_" + name, () => Texte.T("B_" + name), lesen, null, einheit, nachkomma, zahl: einheit is not null, berechnet: true);
    private static Liste R<T>(Func<Raum, IEnumerable<T>> teile, string[] standard, params Spalte[] b) where T : Datensatz =>
        new(typeof(T), d => d.Raeume.SelectMany(r => teile(r).Select(x => new Zeile(x, r, null))), standard, b);
    private static Liste W<T>(Func<Wand, IEnumerable<T>> teile, string[] standard, params Spalte[] b) where T : Datensatz =>
        new(typeof(T), d => d.Raeume.SelectMany(r => r.Waende.SelectMany(w => teile(w).Select(x => new Zeile(x, r, w)))), standard, b);

    private static Einheitsmasse M(Zeile z, Projektdaten d) => Raumeinheiten.Masse(d.Projekt, (Raumeinheit)z.Satz);
    private static Spalte WartungFaellig => B("NaechsteWartung", (z, _) => Berechnung.NaechsteWartung((IWartbar)z.Satz), null);

    /// <summary>Reihenfolge zugleich Importreihenfolge: Übergeordnetes zuerst.</summary>
    public static readonly IReadOnlyList<Liste> Alle =
    [
        new(typeof(Raumeinheit), d => d.Einheiten, [new("Gebaeude", () => Texte.T("Typ_Gebaeude"), (z, _) => ((Raumeinheit)z.Satz).Gebaeude?.Kurz)],
            ["Gebaeude", "Kurz", "Name", "Art", "B_Geschosse", "B_Gesamthoehe", "B_Gesamtflaeche"],
            B("Geschosse", (z, d) => M(z, d).VonBis, null), B("Gesamthoehe", (z, d) => M(z, d).HoeheMm, "mm", 0), B("Gesamtflaeche", (z, d) => M(z, d).Flaeche, "m²"),
            B("FehlendeGeschosse", (z, d) => string.Join(", ", M(z, d).Fehlend.Select(g => g.Kurz)), null)),
        new(typeof(Raum), d => d.Raeume.Select(r => new Zeile(r, r, null)), ["Nummer", "Bezeichnung", "Nutzungsart", "Flaechenart", "Flaeche", "HoeheMm"],
            B("Volumen", (z, _) => Berechnung.Volumen(z.Raum!), "m³"), B("Luftwechsel", (z, _) => Berechnung.Luftwechsel(z.Raum!), "1/h"), B("Zuluft", (z, _) => Berechnung.Zuluft(z.Raum!), "m³/h", 1),
            B("Luftbilanz", (z, _) => Berechnung.Luftbilanz(z.Raum!), "m³/h", 1), B("Heizleistung", (z, _) => Berechnung.Heizleistung(z.Raum!), "W"),
            B("UmfangBrutto", (z, _) => Berechnung.UmfangBrutto(z.Raum!), "m"), B("UmfangNetto", (z, d) => Berechnung.UmfangNetto(z.Raum!, d.Abzug), "m"),
            B("WandNetto", (z, d) => z.Raum!.Waende.Sum(w => Berechnung.WandflaecheNetto(w, d.Abzug)), "m²"),
            B("Abweichungen", (z, d) => SollIst.Titel(z.Raum!, d.Projekt, Erfuellung.Abweichung), null), B("OffeneAnforderungen", (z, d) => SollIst.Titel(z.Raum!, d.Projekt, Erfuellung.Offen), null)),
        R(r => r.Waende, ["Nummer", "LaengeMm", "HoeheMm", "Aufbau", "Farbe", "B_WandBrutto", "B_WandNetto"],
            B("WandBrutto", (z, _) => Berechnung.WandflaecheBrutto((Wand)z.Satz), "m²"), B("WandNetto", (z, d) => Berechnung.WandflaecheNetto((Wand)z.Satz, d.Abzug), "m²")),
        W(w => w.Fenster, ["Nummer", "BreiteMm", "HoeheMm", "Fensterart", "UWert", "Einbruchschutz"], B("Fensterflaeche", (z, _) => Berechnung.Fensterflaeche((Fenster)z.Satz), "m²")),
        new(typeof(Tuer), d => d.Tueren.Select(t => new Zeile(t, null, null)), ["Nummer", "BreiteMm", "HoeheMm", "Tuertyp", "Schlagrichtung", "Brandschutz", "Schalldaemmung"], WartungFaellig),
        W(w => w.Tuerseiten, ["Tuer", "Zugangskontrolle", "Bandseite", "Tueroeffner", "Scharfschaltung"]),
        W(w => w.Heizkoerper, ["Hersteller", "Modell", "LaengeMm", "HoeheMm", "Leistung", "VoreinstellungThermostat"], WartungFaellig),
        W(w => w.Sanitaerobjekte, ["Art", "Anzahl", "Hersteller", "Material"]),
        W(w => w.Medienanschluesse, ["Art", "Anzahl", "Nennweite", "Bemerkung"]),
        R(r => r.Leuchten, ["Art", "Anzahl", "Beleuchtungsstaerke", "Montage", "Leuchtmittel", "B_Beleuchtungsleistung"], B("Beleuchtungsleistung", (z, _) => Berechnung.Beleuchtungsleistung((Leuchte)z.Satz), "W")),
        R(r => r.Elektroanschluesse, ["Art", "Anzahl", "Montage", "Schutzart", "Spannung", "Stromversorgung"]),
        R(r => r.Datenanschluesse, ["Art", "Anzahl", "Montage", "Netz"]),
        R(r => r.Brandmelder, ["Art", "Anzahl", "Bemerkung"], WartungFaellig),
        R(r => r.Entwaesserungen, ["Art", "Anzahl", "Nennweite", "Material"]),
        R(r => r.Entnahmestellen, ["Art", "Anzahl", "Warmwasser", "SpuelintervallTage", "LetzteSpuelung", "B_NaechsteSpuelung"], B("NaechsteSpuelung", (z, _) => Berechnung.NaechsteSpuelung((Entnahmestelle)z.Satz), null)),
        new(typeof(Ausstattung), d => d.Raeume.SelectMany(r => r.Ausstattungen.Select(x => new Zeile(x, r, null))).Concat(d.Einheiten.SelectMany(e => e.Ausstattungen).Select(x => new Zeile(x, null, null))), ["Bezeichnung", "Anzahl", "Hersteller", "Typ", "Inventarnummer", "B_NaechsteWartung"], WartungFaellig),
        // Türen verbinden zwei Räume; ihre Wartungen stehen deshalb einmal je Tür ohne Raum
        new(typeof(Wartung), d => d.Raeume.SelectMany(r => r.Ausstattungen.Concat<IWartbar>(r.Waende.SelectMany(w => w.Heizkoerper)).Concat(r.Brandmelder).SelectMany(b => b.Wartungen).Select(w => new Zeile(w, r, null)))
            .Concat(d.Einheiten.SelectMany(e => e.Ausstattungen).SelectMany(a => a.Wartungen).Concat(d.Tueren.SelectMany(t => t.Wartungen)).Select(w => new Zeile(w, null, null))), ["Bauteilart", "Bauteil", "Datum", "Beschreibung", "Firma", "Kosten"]),
        OhneImport(R(r => r.Staende, ["Gewerk", "SollBeginn", "SollEnde", "Stand", "AusgefuehrtAm", "AusgefuehrtVon", "AbgenommenAm", "AbgenommenVon"])),
        OhneImport(R(r => r.Maengel, ["Nummer", "Gewerk", "Beschreibung", "Wesentlich", "Firma", "Frist", "Status"])),
        new(typeof(Bedarf), d => d.Projekt.Bedarfe, [new("Raumtyp", () => Texte.T("Typ_Raumtyp"), (z, _) => ((Bedarf)z.Satz).Raumtyp?.Name), new("Gebaeude", () => Texte.T("Typ_Gebaeude"), (z, _) => ((Bedarf)z.Satz).Gebaeude?.Kurz)],
            ["Raumtyp", "Gebaeude", "Anzahl", "SollFlaeche", "Bemerkung"]),
        new(typeof(Preisposition), d => d.Projekt.Preise, [], ["Bauteilart", "Schluessel", "Bezeichnung", "Kostengruppe", "Gewerk", "Einheitspreis", "Einheit", "Zaehlweise", "Preisstand"]) { Kostenliste = true }
    ];

    public static IEnumerable<Liste> Fuer(bool kosten) => Alle.Where(l => kosten || !l.Kostenliste);

    public static Liste Von(string name) => Alle.FirstOrDefault(l => l.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) ?? Alle.First(l => l.Typ == typeof(Raum));
}
