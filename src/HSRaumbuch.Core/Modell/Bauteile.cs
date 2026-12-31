namespace HubeSoft.Raumbuch.Modell;

[Datensatzart(Fachbereich.Architektur)]
public class Wand : Datensatz, IRaumteil, IGekennzeichnet
{
    public int RaumId { get; set; }
    public Raum? Raum { get; set; }
    /// <summary>Üblich: Himmelsrichtung, bei mehreren im Uhrzeigersinn nummeriert (N, O1, O2 …).</summary>
    [Feld("Stamm", Pflicht = true, Laenge = 20, Kopierbar = false)] public string Nummer { get; set; } = "";
    [Feld("Stamm", Einheit = "mm", Min = 0, Max = 1000000)] public int? LaengeMm { get; set; }
    [Feld("Stamm", Einheit = "mm", Min = 0, Max = 100000)] public int? HoeheMm { get; set; }
    [Feld("Stamm", Einheit = "mm", Min = 0, Max = 10000)] public int? DickeMm { get; set; }
    [Feld("Stamm", Katalog = "Wandaufbau")] public string? Aufbau { get; set; }
    /// <summary>Bestimmt Kostengruppe 330 oder 340 und ob der Wandkern mit dem Nachbarraum geteilt wird.</summary>
    [Feld("Stamm")] public bool Aussenwand { get; set; }
    [Feld("Stamm")] public string? Farbe { get; set; }
    [Feld("Stamm", Mehrzeilig = true, Laenge = 2000)] public string? Bemerkung { get; set; }
    [Feld("Kennzeichen", Kopierbar = false)] public string? Kennzeichen { get; set; }
    [Feld("Kennzeichen", Laenge = 60)] public string? Klasse { get; set; }
    /// <summary>Kante des importierten Umrisses (ab 1), zu der die Wand gehört. Nur vom Import gesetzt.</summary>
    public int? KanteNr { get; set; }
    public List<Fenster> Fenster { get; set; } = [];
    public List<Tuerseite> Tuerseiten { get; set; } = [];
    public List<Heizkoerper> Heizkoerper { get; set; } = [];
    public List<Sanitaerobjekt> Sanitaerobjekte { get; set; } = [];
    public List<Medienanschluss> Medienanschluesse { get; set; } = [];
}

[Datensatzart(Fachbereich.Architektur)]
public class Fenster : Datensatz, IWandteil, IGekennzeichnet
{
    public int WandId { get; set; }
    public Wand? Wand { get; set; }
    [Feld("Stamm", Pflicht = true, Laenge = 40, Kopierbar = false)] public string Nummer { get; set; } = "";
    [Feld("Stamm", Einheit = "mm", Min = 0, Max = 100000)] public int? BreiteMm { get; set; }
    [Feld("Stamm", Einheit = "mm", Min = 0, Max = 100000)] public int? HoeheMm { get; set; }
    [Feld("Stamm", Einheit = "mm", Min = 0, Max = 100000)] public int? BruestungMm { get; set; }
    /// <summary>Abstand der linken Kante von der linken Wandecke, vom Raum aus gesehen. Leer: die 3D-Ansicht verteilt selbst.</summary>
    [Feld("Stamm", Einheit = "mm", Min = 0, Max = 1000000, Kopierbar = false)] public int? AbstandMm { get; set; }
    [Feld("Stamm")] public string? Fensterart { get; set; }
    [Feld("Stamm")] public string? Oeffnungsart { get; set; }
    [Feld("Stamm")] public string? Oberlicht { get; set; }
    [Feld("Stamm", Katalog = "Sonnenschutz")] public string? Sonnenschutz { get; set; }
    [Feld("Glas")] public string? Glastyp { get; set; }
    [Feld("Glas", Einheit = "mm", Min = 0, Max = 500, Nachkomma = 1)] public decimal? GlasdickeMm { get; set; }
    [Feld("Glas", Einheit = "W/(m²·K)", Min = 0, Max = 20, Nachkomma = 3)] public decimal? UWert { get; set; }
    [Feld("Glas", Min = 0, Max = 1)] public decimal? GWert { get; set; }
    [Feld("Rahmen")] public string? Rahmenmaterial { get; set; }
    [Feld("Rahmen")] public string? Rahmengruppe { get; set; }
    [Feld("Rahmen")] public bool? Waermegedaemmt { get; set; }
    [Feld("Rahmen", Einheit = "mm", Min = 0, Max = 1000)] public int? ProfiltiefeMm { get; set; }
    [Feld("Rahmen", Einheit = "mm", Min = 0, Max = 1000)] public int? ProfilansichtMm { get; set; }
    [Feld("Rahmen")] public string? Beschlag { get; set; }
    [Feld("Fensterbank")] public string? BankInnenMaterial { get; set; }
    [Feld("Fensterbank", Einheit = "mm", Min = 0, Max = 100000)] public int? BankInnenLaengeMm { get; set; }
    [Feld("Fensterbank", Einheit = "mm", Min = 0, Max = 10000)] public int? BankInnenTiefeMm { get; set; }
    [Feld("Fensterbank", Einheit = "mm", Min = 0, Max = 1000)] public int? BankInnenDickeMm { get; set; }
    [Feld("Fensterbank")] public string? BankAussenMaterial { get; set; }
    [Feld("Fensterbank", Einheit = "mm", Min = 0, Max = 100000)] public int? BankAussenLaengeMm { get; set; }
    [Feld("Fensterbank", Einheit = "mm", Min = 0, Max = 10000)] public int? BankAussenTiefeMm { get; set; }
    [Feld("Fensterbank", Einheit = "mm", Min = 0, Max = 1000)] public int? BankAussenDickeMm { get; set; }
    [Feld("Sicherheit", Katalog = "FensterBrandschutz")] public string? Brandschutz { get; set; }
    [Feld("Sicherheit", Katalog = "Einbruchschutz")] public string? Einbruchschutz { get; set; }
    [Feld("Sicherheit", Min = 0, Max = 100)] public int? Magnetkontakte { get; set; }
    [Feld("Sicherheit", Min = 0, Max = 100)] public int? Riegelkontakte { get; set; }
    [Feld("Sicherheit", Min = 0, Max = 100)] public int? Glasbruchmelder { get; set; }
    [Feld("Bemerkung", Mehrzeilig = true, Laenge = 2000)] public string? Bemerkung { get; set; }
    [Feld("Kennzeichen", Kopierbar = false)] public string? Kennzeichen { get; set; }
    [Feld("Kennzeichen", Laenge = 60)] public string? Klasse { get; set; }
}

/// <summary>Eine Tür gehört zum Gebäude und verbindet über ihre Seiten höchstens zwei Wände.</summary>
[Datensatzart(Fachbereich.Architektur)]
public class Tuer : Datensatz, IWartbar, IGekennzeichnet
{
    public int GebaeudeId { get; set; }
    public Gebaeude? Gebaeude { get; set; }
    [Feld("Stamm", Pflicht = true, Laenge = 40, Kopierbar = false)] public string Nummer { get; set; } = "";
    [Feld("Stamm", Einheit = "mm", Min = 0, Max = 100000)] public int? BreiteMm { get; set; }
    [Feld("Stamm", Einheit = "mm", Min = 0, Max = 100000)] public int? HoeheMm { get; set; }
    [Feld("Stamm", Katalog = "Tueroeffnungsart")] public string? Oeffnungsart { get; set; }
    [Feld("Stamm", Katalog = "Schlagrichtung")] public string? Schlagrichtung { get; set; }
    [Feld("Stamm", Katalog = "Tuertyp")] public string? Tuertyp { get; set; }
    [Feld("Stamm", Einheit = "dB", Min = 0, Max = 120)] public int? Schalldaemmung { get; set; }
    [Feld("Stamm")] public bool? Rahmentuer { get; set; }
    [Feld("Stamm")] public bool? Tuerstopper { get; set; }
    [Feld("Stamm", Laenge = 255)] public string? Anforderungen { get; set; }
    [Feld("Stamm", Mehrzeilig = true, Laenge = 2000)] public string? Bemerkung { get; set; }
    [Feld("Blatt")] public string? Material { get; set; }
    [Feld("Blatt", Einheit = "mm", Min = 0, Max = 1000)] public int? DickeMm { get; set; }
    [Feld("Blatt")] public string? Innenleben { get; set; }
    [Feld("Blatt")] public string? Farbe { get; set; }
    [Feld("Blatt")] public string? Falz { get; set; }
    [Feld("Blatt")] public string? Dichtung { get; set; }
    [Feld("Blatt")] public string? Glasausschnitt { get; set; }
    [Feld("Blatt", Einheit = "kg", Min = 0, Max = 10000)] public int? Gewicht { get; set; }
    [Feld("Zarge")] public string? Zargentyp { get; set; }
    [Feld("Zarge")] public string? Zargenmaterial { get; set; }
    [Feld("Zarge")] public string? Zargenfarbe { get; set; }
    [Feld("Zarge")] public string? Zargenfalz { get; set; }
    [Feld("Zarge")] public string? Zargendichtung { get; set; }
    [Feld("Zarge")] public string? Oberlicht { get; set; }
    [Feld("Baender", Katalog = "Bandqualitaet")] public string? Bandqualitaet { get; set; }
    [Feld("Baender", Katalog = "Bandtyp")] public string? Bandtyp { get; set; }
    [Feld("Baender", Min = 0, Max = 20)] public int? Bandanzahl { get; set; }
    [Feld("Baender")] public string? Bandmaterial { get; set; }
    [Feld("Baender", Katalog = "Bandlagerung")] public string? Bandlagerung { get; set; }
    [Feld("Baender", Katalog = "Bandverstellung")] public string? Bandverstellung { get; set; }
    [Feld("Baender", Einheit = "kg", Min = 0, Max = 10000)] public int? Bandbelastbarkeit { get; set; }
    [Feld("Beschlag", Katalog = "Beschlagsart")] public string? Beschlagsart { get; set; }
    [Feld("Beschlag")] public string? Beschlagsqualitaet { get; set; }
    [Feld("Beschlag")] public string? Beschlagsmaterial { get; set; }
    [Feld("Beschlag")] public string? Druecker { get; set; }
    [Feld("Beschlag")] public string? Knopf { get; set; }
    [Feld("Beschlag")] public string? Rosette { get; set; }
    [Feld("Beschlag")] public string? Stossgriff { get; set; }
    [Feld("Beschlag")] public string? Obentuerschliesser { get; set; }
    [Feld("Schloss")] public string? Schlosstyp { get; set; }
    [Feld("Schloss")] public string? Schliesswerk { get; set; }
    [Feld("Schloss")] public string? Zylinderlaenge { get; set; }
    [Feld("Schloss", Kopierbar = false)] public string? Schluesselnummer { get; set; }
    [Feld("Schloss")] public bool? Panikfunktion { get; set; }
    [Feld("Zweifluegelig", Einheit = "mm", Min = 0, Max = 100000)] public int? StandfluegelMm { get; set; }
    [Feld("Zweifluegelig")] public string? StandfluegelBeschlag { get; set; }
    [Feld("Zweifluegelig")] public string? StandfluegelSchliesser { get; set; }
    [Feld("Zweifluegelig")] public string? Bodenhuelse { get; set; }
    [Feld("Zweifluegelig")] public bool? StandfluegelGlas { get; set; }
    [Feld("Zweifluegelig")] public bool? Schliessfolge { get; set; }
    [Feld("Zweifluegelig")] public bool? Falztreibriegel { get; set; }
    [Feld("Zweifluegelig")] public bool? StandfluegelPanik { get; set; }
    [Feld("Sicherheit", Katalog = "TuerBrandschutz")] public string? Brandschutz { get; set; }
    [Feld("Sicherheit", Katalog = "Einbruchschutz")] public string? Einbruchschutz { get; set; }
    [Feld("Sicherheit", Min = 0, Max = 100)] public int? Magnetkontakte { get; set; }
    [Feld("Sicherheit", Min = 0, Max = 100)] public int? Riegelkontakte { get; set; }
    [Feld("Sicherheit", Min = 0, Max = 100)] public int? Sperrelemente { get; set; }
    [Feld("Wartung")] public DateOnly? InBetriebAb { get; set; }
    [Feld("Wartung", Einheit = "d", Min = 1, Max = 3650)] public int? WartungsintervallTage { get; set; }
    [Feld("Kennzeichen", Kopierbar = false)] public string? Kennzeichen { get; set; }
    [Feld("Kennzeichen", Laenge = 60)] public string? Klasse { get; set; }
    public List<Wartung> Wartungen { get; set; } = [];
    public List<Tuerseite> Seiten { get; set; } = [];
}

[Datensatzart(Fachbereich.Architektur | Fachbereich.ELT)]
public class Tuerseite : Datensatz, IWandteil
{
    public int TuerId { get; set; }
    public Tuer? Tuer { get; set; }
    public int WandId { get; set; }
    public Wand? Wand { get; set; }
    /// <summary>Abstand der linken Kante von der linken Wandecke, vom Raum aus gesehen. Leer: die 3D-Ansicht verteilt selbst.</summary>
    [Feld("Stamm", Einheit = "mm", Min = 0, Max = 1000000, Kopierbar = false)] public int? AbstandMm { get; set; }
    [Feld("Stamm", Katalog = "Zugangskontrolle")] public string? Zugangskontrolle { get; set; }
    [Feld("Stamm")] public bool? Bandseite { get; set; }
    [Feld("Stamm")] public bool? Tueroeffner { get; set; }
    [Feld("Stamm")] public bool? Scharfschaltung { get; set; }
    [Feld("Stamm")] public bool? Nutzungsrelevant { get; set; }
    [Feld("Stamm", Mehrzeilig = true, Laenge = 2000)] public string? Bemerkung { get; set; }
}

[Datensatzart(Fachbereich.HLS)]
public class Heizkoerper : Datensatz, IWandteil, IWartbar, IGekennzeichnet
{
    public int WandId { get; set; }
    public Wand? Wand { get; set; }
    [Feld("Stamm")] public string? Hersteller { get; set; }
    [Feld("Stamm")] public string? Modell { get; set; }
    [Feld("Stamm", Einheit = "mm", Min = 0, Max = 100000)] public int? LaengeMm { get; set; }
    [Feld("Stamm", Einheit = "mm", Min = 0, Max = 100000)] public int? HoeheMm { get; set; }
    [Feld("Stamm", Einheit = "mm", Min = 0, Max = 10000)] public int? TiefeMm { get; set; }
    /// <summary>Abstand der linken Kante von der linken Wandecke, vom Raum aus gesehen. Leer: die 3D-Ansicht verteilt selbst.</summary>
    [Feld("Stamm", Einheit = "mm", Min = 0, Max = 1000000, Kopierbar = false)] public int? AbstandMm { get; set; }
    [Feld("Stamm", Einheit = "W", Min = 0, Max = 1000000)] public int? Leistung { get; set; }
    [Feld("Stamm")] public string? Farbe { get; set; }
    [Feld("Ventil", Min = 0, Max = 100, Nachkomma = 1)] public decimal? VoreinstellungThermostat { get; set; }
    [Feld("Ventil", Min = 0, Max = 100, Nachkomma = 1)] public decimal? VoreinstellungRuecklauf { get; set; }
    [Feld("Ventil")] public string? Thermostatkopf { get; set; }
    [Feld("Ventil")] public string? Verschraubung { get; set; }
    [Feld("Ventil")] public string? Ventilunterteil { get; set; }
    [Feld("Wartung")] public DateOnly? InBetriebAb { get; set; }
    [Feld("Wartung", Einheit = "d", Min = 1, Max = 3650)] public int? WartungsintervallTage { get; set; }
    public List<Wartung> Wartungen { get; set; } = [];
    [Feld("Bemerkung", Mehrzeilig = true, Laenge = 2000)] public string? Bemerkung { get; set; }
    [Feld("Kennzeichen", Kopierbar = false)] public string? Kennzeichen { get; set; }
    [Feld("Kennzeichen", Laenge = 60)] public string? Klasse { get; set; }
}

[Datensatzart(Fachbereich.HLS)]
public class Sanitaerobjekt : Datensatz, IWandteil, IGekennzeichnet
{
    public int WandId { get; set; }
    public Wand? Wand { get; set; }
    [Feld("Stamm", Pflicht = true, Katalog = "Sanitaerobjekt")] public string Art { get; set; } = "";
    [Feld("Stamm", Min = 1, Max = 1000)] public int Anzahl { get; set; } = 1;
    [Feld("Stamm")] public string? Hersteller { get; set; }
    [Feld("Stamm")] public string? Material { get; set; }
    [Feld("Stamm")] public string? Farbe { get; set; }
    [Feld("Stamm", Mehrzeilig = true, Laenge = 2000)] public string? Bemerkung { get; set; }
    [Feld("Kennzeichen", Kopierbar = false)] public string? Kennzeichen { get; set; }
    [Feld("Kennzeichen", Laenge = 60)] public string? Klasse { get; set; }
}

/// <summary>TGA-Anschluss für Medien wie Druckluft, Dampf oder VE-Wasser.</summary>
[Datensatzart(Fachbereich.HLS)]
public class Medienanschluss : Datensatz, IWandteil, IGekennzeichnet
{
    public int WandId { get; set; }
    public Wand? Wand { get; set; }
    [Feld("Stamm", Pflicht = true, Katalog = "Medium")] public string Art { get; set; } = "";
    [Feld("Stamm", Min = 1, Max = 1000)] public int Anzahl { get; set; } = 1;
    [Feld("Stamm", Laenge = 20)] public string? Nennweite { get; set; }
    [Feld("Stamm", Mehrzeilig = true, Laenge = 2000)] public string? Bemerkung { get; set; }
    [Feld("Kennzeichen", Kopierbar = false)] public string? Kennzeichen { get; set; }
    [Feld("Kennzeichen", Laenge = 60)] public string? Klasse { get; set; }
}
