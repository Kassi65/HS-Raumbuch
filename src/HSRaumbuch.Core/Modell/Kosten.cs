namespace HubeSoft.Raumbuch.Modell;

/// <summary>Was eine Preisposition bepreist. Als Zahl gespeichert: neue Werte nur hinten anfügen.</summary>
public enum Preisart
{
    Wand, Boden, Decke, Sockel, Fenster, Tuer, Heizkoerper, Sanitaerobjekt, Medienanschluss, Leuchte, Elektroanschluss, Datenanschluss, Brandmelder,
    Entwaesserung, Entnahmestelle, Ausstattung, ZuluftAuslass, AbluftAuslass, Raumflaeche, Sonnenschutz
}
public enum Einheit { M2, M, Stueck }
/// <summary>Eine Innenwand ist in beiden Räumen erfasst: Putz zählt je Raumseite, der Wandkern als geteiltes Bauteil je Raum zur Hälfte.</summary>
public enum Zaehlweise { JeRaumseite, GeteiltesBauteil }

/// <summary>Einheitspreis netto. Ohne Projekt gehört er zur zentralen Preisliste. Sichtbar nur mit Kostenrecht.</summary>
[Datensatzart(Fachbereich.Keiner)]
public class Preisposition : Datensatz
{
    public int? ProjektId { get; set; }
    public Projekt? Projekt { get; set; }
    [Feld("Stamm")] public Preisart Bauteilart { get; set; }
    /// <summary>Aufbau, Typ oder Art des Bauteils; leer = gilt für alle ohne eigene Position.</summary>
    [Feld("Stamm")] public string? Schluessel { get; set; }
    [Feld("Stamm", Pflicht = true, Laenge = 200)] public string Bezeichnung { get; set; } = "";
    [Feld("Stamm", Pflicht = true, Katalog = "Kostengruppe")] public string Kostengruppe { get; set; } = "";
    /// <summary>Für die Ausschreibung; leer = Vorgabe der Bauteilart.</summary>
    [Feld("Stamm", Katalog = "Gewerk")] public string? Gewerk { get; set; }
    [Feld("Stamm")] public Einheit Einheit { get; set; }
    [Feld("Stamm", Einheit = "€", Min = 0, Max = 100000000)] public decimal Einheitspreis { get; set; }
    [Feld("Stamm")] public Zaehlweise Zaehlweise { get; set; }
    [Feld("Stamm")] public DateOnly? Preisstand { get; set; }
    /// <summary>Beschreibung der Leistung für die Ausschreibung.</summary>
    [Feld("Stamm", Mehrzeilig = true, Laenge = 8000)] public string? Langtext { get; set; }
    [Feld("Stamm", Mehrzeilig = true, Laenge = 2000)] public string? Bemerkung { get; set; }
}
