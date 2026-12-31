namespace HubeSoft.Raumbuch.Modell;

/// <summary>Grundlage aller Fachdaten. Version ist der Merker gegen gleichzeitiges Überschreiben.</summary>
public abstract class Datensatz
{
    public int Id { get; set; }
    public int Version { get; set; }
    public DateTime GeaendertUtc { get; set; }
    public string GeaendertVon { get; set; } = "";
}

/// <summary>Trägt einen Code aus dem Klassifikationssystem des Projekts.</summary>
public interface IKlassifiziert { int Id { get; } string? Klasse { get; } }
/// <summary>Trägt zusätzlich ein Referenzkennzeichen, das im ganzen Projekt nur einmal vorkommt. Wie es gebildet wird, legt das Projektteam fest.</summary>
public interface IGekennzeichnet : IKlassifiziert { string? Kennzeichen { get; } }
public interface IRaumteil { int RaumId { get; set; } }
public interface IWandteil { int WandId { get; set; } }
/// <summary>Bauteil mit wiederkehrender Wartung.</summary>
public interface IWartbar
{
    int Id { get; }
    DateOnly? InBetriebAb { get; }
    int? WartungsintervallTage { get; }
    DateOnly? Stilllegung => null;
    List<Wartung> Wartungen { get; }
}

/// <summary>Namen sind die zweistelligen Sprachkürzel.</summary>
public enum Austauschsprache { De, En, Es, Fr }

[Datensatzart(Fachbereich.Keiner)]
public class Projekt : Datensatz
{
    [Feld("Stamm", Laenge = 40)] public string? Nummer { get; set; }
    [Feld("Stamm", Pflicht = true)] public string Name { get; set; } = "";
    [Feld("Stamm")] public string? Bauherr { get; set; }
    [Feld("Anschrift")] public string? Strasse { get; set; }
    [Feld("Anschrift", Laenge = 12)] public string? Plz { get; set; }
    [Feld("Anschrift")] public string? Ort { get; set; }
    /// <summary>Öffnungen über dieser Fläche werden von der Wandfläche abgezogen.</summary>
    [Feld("Abzug", Einheit = "m²", Min = 0, Max = 100)] public decimal AbzugFlaeche { get; set; } = 2.5m;
    /// <summary>Unterbrechungen über dieser Länge werden vom Umfang abgezogen.</summary>
    [Feld("Abzug", Einheit = "m", Min = 0, Max = 100)] public decimal AbzugLaenge { get; set; } = 1m;
    [Feld("Kosten", Einheit = "%", Min = 0, Max = 100, Kosten = true, NurAdmin = true)] public decimal? Mehrwertsteuer { get; set; } = 19;
    /// <summary>Fortschreibung der Preise auf den Baupreisstand oder die Region.</summary>
    [Feld("Kosten", Einheit = "%", Min = -90, Max = 1000, Kosten = true, NurAdmin = true)] public decimal? Preisanpassung { get; set; }
    [Feld("Kosten", Einheit = "%", Min = 0, Max = 100, Kosten = true, NurAdmin = true)] public decimal? Unvorhergesehenes { get; set; }
    /// <summary>Sprache von Katalogtexten und Beschreibungen in IFC-Dateien. Sie hängt nicht am Nutzer, damit alle dieselbe Datei erhalten.</summary>
    [Feld("Austausch")] public Austauschsprache Austauschsprache { get; set; }
    /// <summary>System, aus dem alle Klassifizierungscodes des Projekts stammen.</summary>
    [Feld("Klassifizierung")] public string? Klassifikationssystem { get; set; }
    [Feld("Klassifizierung", Laenge = 40)] public string? Klassifikationsausgabe { get; set; }
    [Feld("Bemerkung", Mehrzeilig = true, Laenge = 2000)] public string? Bemerkung { get; set; }
    public List<Gebaeude> Gebaeude { get; set; } = [];
    public List<Raumtyp> Raumtypen { get; set; } = [];
    public List<Bedarf> Bedarfe { get; set; } = [];
    public List<Merkmaldefinition> Merkmale { get; set; } = [];
    /// <summary>Nur mit Kostenrecht gefüllt.</summary>
    public List<Preisposition> Preise { get; set; } = [];
}

/// <summary>Bedarfsprogramm: gewünschte Räume eines Typs, wahlweise je Gebäude.</summary>
[Datensatzart(Fachbereich.Architektur)]
public class Bedarf : Datensatz
{
    public int ProjektId { get; set; }
    public Projekt? Projekt { get; set; }
    public int RaumtypId { get; set; }
    public Raumtyp? Raumtyp { get; set; }
    public int? GebaeudeId { get; set; }
    public Gebaeude? Gebaeude { get; set; }
    [Feld("Stamm", Min = 1, Max = 10000)] public int Anzahl { get; set; } = 1;
    /// <summary>Je Raum; leer = Mindestfläche des Raumtyps.</summary>
    [Feld("Stamm", Einheit = "m²", Min = 0, Max = 100000)] public decimal? SollFlaeche { get; set; }
    [Feld("Stamm", Mehrzeilig = true, Laenge = 2000)] public string? Bemerkung { get; set; }
}

[Datensatzart(Fachbereich.Keiner)]
public class Gebaeude : Datensatz, IGekennzeichnet
{
    public int ProjektId { get; set; }
    public Projekt? Projekt { get; set; }
    [Feld("Stamm", Pflicht = true, Laenge = 20)] public string Kurz { get; set; } = "";
    [Feld("Stamm", Pflicht = true)] public string Name { get; set; } = "";
    [Feld("Anschrift")] public string? Strasse { get; set; }
    [Feld("Anschrift", Laenge = 12)] public string? Plz { get; set; }
    [Feld("Anschrift")] public string? Ort { get; set; }
    [Feld("Bemerkung", Mehrzeilig = true, Laenge = 2000)] public string? Bemerkung { get; set; }
    [Feld("Kennzeichen", Kopierbar = false)] public string? Kennzeichen { get; set; }
    [Feld("Kennzeichen", Laenge = 60)] public string? Klasse { get; set; }
    public List<Geschoss> Geschosse { get; set; } = [];
    public List<Bereich> Bereiche { get; set; } = [];
    public List<Raumeinheit> Raumeinheiten { get; set; } = [];
    public List<Raum> Raeume { get; set; } = [];
    public List<Tuer> Tueren { get; set; } = [];
}

[Datensatzart(Fachbereich.Architektur)]
public class Geschoss : Datensatz, IGekennzeichnet
{
    public int GebaeudeId { get; set; }
    public Gebaeude? Gebaeude { get; set; }
    [Feld("Stamm", Pflicht = true, Laenge = 20)] public string Kurz { get; set; } = "";
    [Feld("Stamm", Pflicht = true)] public string Name { get; set; } = "";
    /// <summary>Höhenlage der Oberkante Fertigfußboden, zugleich Sortierung von unten nach oben.</summary>
    [Feld("Stamm", Einheit = "mm", Min = -100000, Max = 1000000)] public int HoehenlageMm { get; set; }
    [Feld("Bemerkung", Mehrzeilig = true, Laenge = 2000)] public string? Bemerkung { get; set; }
    [Feld("Kennzeichen", Kopierbar = false)] public string? Kennzeichen { get; set; }
    [Feld("Kennzeichen", Laenge = 60)] public string? Klasse { get; set; }
}

[Datensatzart(Fachbereich.Architektur)]
public class Bereich : Datensatz, IGekennzeichnet
{
    public int GebaeudeId { get; set; }
    public Gebaeude? Gebaeude { get; set; }
    [Feld("Stamm", Pflicht = true, Laenge = 20)] public string Kurz { get; set; } = "";
    [Feld("Stamm", Pflicht = true)] public string Name { get; set; } = "";
    [Feld("Bemerkung", Mehrzeilig = true, Laenge = 2000)] public string? Bemerkung { get; set; }
    [Feld("Kennzeichen", Kopierbar = false)] public string? Kennzeichen { get; set; }
    [Feld("Kennzeichen", Laenge = 60)] public string? Klasse { get; set; }
}

public enum Raumeinheitsart { Treppenhaus, Aufzugsschacht, Installationsschacht, Atrium, Sonstige }

/// <summary>
/// Fasst Räume mehrerer Geschosse zusammen, z. B. ein Treppenhaus. Ihr Soll gilt für alle zugeordneten Räume; Flächen und Bauteile bleiben an den Räumen.
/// Unabhängig vom Bereich: Ein Raum kann zugleich zum „Nordflügel“ und zu „TH-01“ gehören.
/// </summary>
[Datensatzart(Fachbereich.Architektur)]
public class Raumeinheit : Datensatz, IGekennzeichnet, IMerkmaltraeger
{
    public int GebaeudeId { get; set; }
    public Gebaeude? Gebaeude { get; set; }
    [Feld("Stamm", Pflicht = true, Laenge = 20)] public string Kurz { get; set; } = "";
    [Feld("Stamm", Pflicht = true)] public string Name { get; set; } = "";
    [Feld("Stamm")] public Raumeinheitsart Art { get; set; }
    // Soll wie am Raumtyp, aber ohne Mindestfläche: Die gilt je Raum. Leer = es gilt der Raumtyp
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
    // Die Rauchableitung betrifft die ganze Einheit, deshalb stehen Soll und Ist hier und nicht an den Räumen
    [Feld("Rauch", Katalog = "Rauchableitung")] public string? SollRauchableitung { get; set; }
    [Feld("Rauch", Katalog = "Rauchableitung")] public string? Rauchableitung { get; set; }
    /// <summary>Freier Querschnitt der Rauchableitung.</summary>
    [Feld("Rauch", Einheit = "m²", Min = 0, Max = 10000)] public decimal? MinRauchquerschnitt { get; set; }
    [Feld("Rauch", Einheit = "m²", Min = 0, Max = 10000)] public decimal? Rauchquerschnitt { get; set; }
    [Feld("Bemerkung", Mehrzeilig = true, Laenge = 2000)] public string? Bemerkung { get; set; }
    [Feld("Kennzeichen", Kopierbar = false)] public string? Kennzeichen { get; set; }
    [Feld("Kennzeichen", Laenge = 60)] public string? Klasse { get; set; }
    /// <summary>Soll eigener Merkmale.</summary>
    public string? Zusatzwerte { get; set; }
    /// <summary>Ausstattung, die der ganzen Einheit dient, z. B. eine Rauchabzugsanlage.</summary>
    public List<Ausstattung> Ausstattungen { get; set; } = [];
}

/// <summary>Vorlage mit Soll-Anforderungen, gegen die Räume geprüft werden.</summary>
[Datensatzart(Fachbereich.Architektur)]
public class Raumtyp : Datensatz, IKlassifiziert, IMerkmaltraeger
{
    public int ProjektId { get; set; }
    public Projekt? Projekt { get; set; }
    [Feld("Stamm", Pflicht = true)] public string Name { get; set; } = "";
    [Feld("Stamm", Katalog = "Nutzungsart")] public string? Nutzungsart { get; set; }
    [Feld("Stamm")] public Flaechenart? Flaechenart { get; set; }
    [Feld("Soll", Einheit = "m²", Min = 0, Max = 100000)] public decimal? MinFlaeche { get; set; }
    [Feld("Soll", Einheit = "mm", Min = 0, Max = 100000)] public int? MinHoeheMm { get; set; }
    [Feld("Soll", Einheit = "°C", Min = -50, Max = 100, Nachkomma = 1)] public decimal? MinTempWinter { get; set; }
    [Feld("Soll", Einheit = "°C", Min = -50, Max = 100, Nachkomma = 1)] public decimal? MaxTempSommer { get; set; }
    [Feld("Soll", Einheit = "%", Min = 0, Max = 100)] public int? MinFeuchte { get; set; }
    [Feld("Soll", Einheit = "%", Min = 0, Max = 100)] public int? MaxFeuchte { get; set; }
    [Feld("Soll")] public bool MussKuehlung { get; set; }
    [Feld("Soll", Einheit = "1/h", Min = 0, Max = 1000)] public decimal? MinLuftwechsel { get; set; }
    [Feld("Soll", Einheit = "dB", Min = 0, Max = 120)] public int? MinSchalldaemmung { get; set; }
    [Feld("Soll", Einheit = "dB(A)", Min = 0, Max = 200)] public int? MaxSchallpegel { get; set; }
    [Feld("Soll", Einheit = "s", Min = 0, Max = 60)] public decimal? MaxNachhallzeit { get; set; }
    [Feld("Soll", Einheit = "lx", Min = 0, Max = 100000)] public int? MinBeleuchtung { get; set; }
    [Feld("Soll", Min = 0, Max = 1000)] public int? MinSteckdosen { get; set; }
    [Feld("Soll", Min = 0, Max = 1000)] public int? MinDatenanschluesse { get; set; }
    [Feld("Soll")] public bool MussBarrierefrei { get; set; }
    [Feld("Soll", Katalog = "Brandschutzklasse")] public string? SollBrandschutz { get; set; }
    /// <summary>Soll eigener Merkmale.</summary>
    public string? Zusatzwerte { get; set; }
    /// <summary>Netto je m² Sollfläche, für den Kostenrahmen.</summary>
    [Feld("Kosten", Einheit = "€/m²", Min = 0, Max = 1000000, Kosten = true)] public decimal? Kostenkennwert { get; set; }
    [Feld("Bemerkung", Mehrzeilig = true, Laenge = 2000)] public string? Bemerkung { get; set; }
    [Feld("Kennzeichen", Laenge = 60)] public string? Klasse { get; set; }
}
