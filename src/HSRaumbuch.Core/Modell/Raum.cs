namespace HubeSoft.Raumbuch.Modell;

/// <summary>Flächenarten der Netto-Raumfläche nach DIN 277.</summary>
public enum Flaechenart { NUF1, NUF2, NUF3, NUF4, NUF5, NUF6, NUF7, TF, VF }

/// <summary>Welcher Wert eingegeben ist. Der jeweils andere wird berechnet und nicht gespeichert.</summary>
public enum Luftvorgabe { Luftwechsel, Volumenstrom }

[Datensatzart(Fachbereich.Architektur)]
public class Raum : Datensatz, IGekennzeichnet, IMerkmaltraeger
{
    public int GebaeudeId { get; set; }
    public Gebaeude? Gebaeude { get; set; }
    public int GeschossId { get; set; }
    public Geschoss? Geschoss { get; set; }
    public int? BereichId { get; set; }
    public Bereich? Bereich { get; set; }
    /// <summary>Geschossübergreifende Einheit, z. B. ein Treppenhaus.</summary>
    public int? RaumeinheitId { get; set; }
    public Raumeinheit? Raumeinheit { get; set; }
    public int? RaumtypId { get; set; }
    public Raumtyp? Raumtyp { get; set; }

    [Feld("Stamm", Pflicht = true, Laenge = 30, Kopierbar = false)] public string Nummer { get; set; } = "";
    [Feld("Stamm", Pflicht = true, Kopierbar = false)] public string Bezeichnung { get; set; } = "";
    [Feld("Stamm", Katalog = "Nutzungsart")] public string? Nutzungsart { get; set; }
    [Feld("Stamm")] public Flaechenart? Flaechenart { get; set; }
    [Feld("Stamm", Einheit = "m²", Min = 0, Max = 100000, Kopierbar = false)] public decimal? Flaeche { get; set; }
    [Feld("Stamm", Einheit = "mm", Min = 0, Max = 100000, Kopierbar = false)] public int? HoeheMm { get; set; }
    [Feld("Stamm", Min = 0, Max = 10000)] public int? Arbeitsplaetze { get; set; }
    [Feld("Stamm", Mehrzeilig = true, Laenge = 2000)] public string? Bemerkung { get; set; }

    [Feld("Ausbau", Katalog = "Bodenaufbau")] public string? Bodenaufbau { get; set; }
    [Feld("Ausbau")] public string? Bodenfarbe { get; set; }
    [Feld("Ausbau", Einheit = "mm", Min = 0, Max = 5000)] public int? BodendickeMm { get; set; }
    [Feld("Ausbau", Katalog = "Rutschfestigkeit")] public string? Rutschfestigkeit { get; set; }
    [Feld("Ausbau", Katalog = "Deckenaufbau")] public string? Deckenaufbau { get; set; }
    [Feld("Ausbau")] public string? Deckenfarbe { get; set; }
    [Feld("Ausbau", Einheit = "kN/m²", Min = 0, Max = 1000)] public decimal? Deckenbelastung { get; set; }

    [Feld("Klima", Einheit = "°C", Min = -50, Max = 100, Nachkomma = 1)] public decimal? TempWinter { get; set; }
    [Feld("Klima", Einheit = "°C", Min = -50, Max = 100, Nachkomma = 1)] public decimal? TempSommer { get; set; }
    [Feld("Klima", Einheit = "%", Min = 0, Max = 100)] public int? Feuchte { get; set; }
    [Feld("Klima")] public bool? AbgesenkterBetrieb { get; set; }
    [Feld("Klima", Einheit = "W", Min = 0, Max = 10000000, Kopierbar = false)] public int? Waermebedarf { get; set; }
    [Feld("Klima", Einheit = "W", Min = 0, Max = 10000000, Kopierbar = false)] public int? Kuehllast { get; set; }
    [Feld("Klima")] public bool? Kuehlung { get; set; }
    [Feld("Klima")] public string? InnereLastenArt { get; set; }
    [Feld("Klima", Einheit = "W", Min = 0, Max = 10000000)] public int? InnereLasten { get; set; }
    [Feld("Klima", Mehrzeilig = true, Laenge = 2000)] public string? KlimaBemerkung { get; set; }

    [Feld("Lueftung")] public Luftvorgabe Luftvorgabe { get; set; }
    [Feld("Lueftung", Einheit = "1/h", Min = 0, Max = 1000)] public decimal? Luftwechsel { get; set; }
    [Feld("Lueftung", Einheit = "m³/h", Min = 0, Max = 10000000, Kopierbar = false)] public decimal? Zuluft { get; set; }
    [Feld("Lueftung", Einheit = "m³/h", Min = 0, Max = 10000000, Kopierbar = false)] public decimal? Abluft { get; set; }
    [Feld("Lueftung", Einheit = "°C", Min = -50, Max = 100, Nachkomma = 1)] public decimal? Zulufttemperatur { get; set; }
    [Feld("Lueftung", Einheit = "Pa", Min = -10000, Max = 10000)] public int? Raumdruck { get; set; }
    [Feld("Lueftung")] public string? ZuluftAuslass { get; set; }
    [Feld("Lueftung", Min = 0, Max = 10000)] public int? ZuluftAuslassAnzahl { get; set; }
    [Feld("Lueftung", Einheit = "mm", Min = 0, Max = 100000)] public int? ZuluftAuslassLaengeMm { get; set; }
    [Feld("Lueftung", Einheit = "mm", Min = 0, Max = 100000)] public int? ZuluftAuslassBreiteMm { get; set; }
    [Feld("Lueftung", Einheit = "mm", Min = 0, Max = 100000)] public int? ZuluftAuslassDurchmesserMm { get; set; }
    [Feld("Lueftung")] public string? ZuluftAuslassFarbe { get; set; }
    [Feld("Lueftung")] public string? AbluftAuslass { get; set; }
    [Feld("Lueftung", Min = 0, Max = 10000)] public int? AbluftAuslassAnzahl { get; set; }
    [Feld("Lueftung", Einheit = "mm", Min = 0, Max = 100000)] public int? AbluftAuslassLaengeMm { get; set; }
    [Feld("Lueftung", Einheit = "mm", Min = 0, Max = 100000)] public int? AbluftAuslassBreiteMm { get; set; }
    [Feld("Lueftung", Einheit = "mm", Min = 0, Max = 100000)] public int? AbluftAuslassDurchmesserMm { get; set; }
    [Feld("Lueftung")] public string? AbluftAuslassFarbe { get; set; }
    [Feld("Lueftung")] public string? Absaugung { get; set; }
    [Feld("Lueftung", Einheit = "m³/h", Min = 0, Max = 10000000)] public decimal? AbsaugungVolumen { get; set; }
    [Feld("Lueftung", Mehrzeilig = true, Laenge = 2000)] public string? LueftungBemerkung { get; set; }

    [Feld("Elektro", Katalog = "Schutzart")] public string? Mindestschutzart { get; set; }
    [Feld("Elektro", Min = 0, Max = 1000)] public int? Bewegungsmelder { get; set; }
    [Feld("Elektro")] public bool? Scharfschaltung { get; set; }
    [Feld("Elektro")] public bool? Wlan { get; set; }
    [Feld("Elektro", Mehrzeilig = true, Laenge = 2000)] public string? ElektroBemerkung { get; set; }

    [Feld("Schutz", Katalog = "Brandschutzklasse")] public string? Brandschutz { get; set; }
    [Feld("Schutz", Einheit = "dB", Min = 0, Max = 120)] public int? Schalldaemmung { get; set; }
    [Feld("Schutz", Einheit = "dB(A)", Min = 0, Max = 200)] public int? Schallpegel { get; set; }
    [Feld("Schutz", Einheit = "s", Min = 0, Max = 60)] public decimal? Nachhallzeit { get; set; }
    [Feld("Schutz", Einheit = "W/(m²·K)", Min = 0, Max = 20, Nachkomma = 3)] public decimal? UWertAussen { get; set; }
    [Feld("Schutz", Mehrzeilig = true, Laenge = 2000)] public string? SchutzBemerkung { get; set; }

    [Feld("Barriere")] public bool? Barrierefrei { get; set; }
    [Feld("Barriere")] public bool? Rollstuhlgerecht { get; set; }
    [Feld("Barriere", Einheit = "mm", Min = 0, Max = 100000)] public int? BewegungsflaecheMm { get; set; }
    [Feld("Barriere", Mehrzeilig = true, Laenge = 2000)] public string? BarriereBemerkung { get; set; }

    [Feld("Hygiene", Katalog = "Reinigungsart")] public string? Reinigungsart { get; set; }
    [Feld("Hygiene", Katalog = "Laborsicherheitsstufe")] public string? Laborsicherheitsstufe { get; set; }
    [Feld("Hygiene", Katalog = "Tierhaltung")] public string? Tierhaltung { get; set; }
    [Feld("Hygiene", Mehrzeilig = true, Laenge = 2000)] public string? HygieneBemerkung { get; set; }

    // Eigenes Soll, gleich benannt wie an Raumeinheit und Raumtyp. Leer = es gilt die Raumeinheit, der Bedarf bzw. der Raumtyp, siehe Fachlogik.SollIst
    [Feld("Soll", Einheit = "m²", Min = 0, Max = 100000)] public decimal? MinFlaeche { get; set; }
    [Feld("Soll", Einheit = "mm", Min = 0, Max = 100000)] public int? MinHoeheMm { get; set; }
    [Feld("Soll", Einheit = "°C", Min = -50, Max = 100, Nachkomma = 1)] public decimal? MinTempWinter { get; set; }
    [Feld("Soll", Einheit = "°C", Min = -50, Max = 100, Nachkomma = 1)] public decimal? MaxTempSommer { get; set; }
    [Feld("Soll", Einheit = "%", Min = 0, Max = 100)] public int? MinFeuchte { get; set; }
    [Feld("Soll", Einheit = "%", Min = 0, Max = 100)] public int? MaxFeuchte { get; set; }
    [Feld("Soll")] public bool? MussKuehlung { get; set; }
    [Feld("Soll", Einheit = "1/h", Min = 0, Max = 1000)] public decimal? MinLuftwechsel { get; set; }
    [Feld("Soll", Einheit = "dB", Min = 0, Max = 120)] public int? MinSchalldaemmung { get; set; }
    [Feld("Soll", Einheit = "dB(A)", Min = 0, Max = 200)] public int? MaxSchallpegel { get; set; }
    [Feld("Soll", Einheit = "s", Min = 0, Max = 60)] public decimal? MaxNachhallzeit { get; set; }
    [Feld("Soll", Einheit = "lx", Min = 0, Max = 100000)] public int? MinBeleuchtung { get; set; }
    [Feld("Soll", Min = 0, Max = 1000)] public int? MinSteckdosen { get; set; }
    [Feld("Soll", Min = 0, Max = 1000)] public int? MinDatenanschluesse { get; set; }
    [Feld("Soll")] public bool? MussBarrierefrei { get; set; }
    [Feld("Soll", Katalog = "Brandschutzklasse")] public string? SollBrandschutz { get; set; }
    [Feld("Kennzeichen", Kopierbar = false)] public string? Kennzeichen { get; set; }
    [Feld("Kennzeichen", Laenge = 60)] public string? Klasse { get; set; }

    /// <summary>Istwerte eigener Merkmale.</summary>
    public string? Zusatzwerte { get; set; }

    /// <summary>Umriss aus DXF oder IFC, siehe <see cref="Fachlogik.Grundriss"/>. Nur vom Import gesetzt; ohne ihn folgt die Raumform aus den Wänden.</summary>
    public string? Umriss { get; set; }
    /// <summary>Lage des Umrisses im Gebäudemodell, siehe <see cref="Fachlogik.Grundriss.LageLesen"/>. Ein Wert, weil die Koordinaten nur zusammen gelten.</summary>
    public string? Lage { get; set; }
    /// <summary>GlobalId des Raums im Gebäudemodell (22 Zeichen, Groß- und Kleinschreibung zählt). Daran wird er bei einem neuen Modellstand erkannt.</summary>
    public string? IfcId { get; set; }

    public List<Wand> Waende { get; set; } = [];
    public List<Leuchte> Leuchten { get; set; } = [];
    public List<Elektroanschluss> Elektroanschluesse { get; set; } = [];
    public List<Datenanschluss> Datenanschluesse { get; set; } = [];
    public List<Brandmelder> Brandmelder { get; set; } = [];
    public List<Entwaesserung> Entwaesserungen { get; set; } = [];
    public List<Entnahmestelle> Entnahmestellen { get; set; } = [];
    public List<Ausstattung> Ausstattungen { get; set; } = [];
    public List<Anhang> Anhaenge { get; set; } = [];
    public List<Raumstand> Staende { get; set; } = [];
    public List<Mangel> Maengel { get; set; } = [];
    public List<Pruefergebnis> Pruefergebnisse { get; set; } = [];

    /// <summary>Fachbereich, der eine Feldgruppe des Raums ändern darf.</summary>
    public static Fachbereich FachDerGruppe(string gruppe) => gruppe switch
    {
        "Klima" or "Lueftung" => Fachbereich.HLS,
        "Elektro" => Fachbereich.ELT,
        "Hygiene" => Fachbereich.Labor | Fachbereich.HLS,
        _ => Fachbereich.Architektur
    };
}
