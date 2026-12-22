namespace HubeSoft.Raumbuch.Modell;

// Als Zahl gespeichert: neue Werte nur hinten anfügen
public enum Baustand { Geplant, Ausgefuehrt, Abgenommen }
public enum Mangelstatus { Offen, Behoben, Geprueft }
public enum Ergebnis { InOrdnung, NichtInOrdnung, Entfaellt }

/// <summary>Stand, Mängel und Prüfergebnisse gehören zu einem Gewerk; dessen Fachbereich entscheidet über das Schreibrecht.</summary>
public interface IGewerkteil : IRaumteil { string Gewerk { get; } }

/// <summary>Stand eines Gewerks in einem Raum. Kein Eintrag = das Gewerk betrifft den Raum nicht.</summary>
[Datensatzart(Fachbereich.Alle)]
public class Raumstand : Datensatz, IGewerkteil
{
    public int RaumId { get; set; }
    public Raum? Raum { get; set; }
    [Feld("Stamm", Pflicht = true, Katalog = "Gewerk", Kopierbar = false)] public string Gewerk { get; set; } = "";
    [Feld("Stamm")] public Baustand Stand { get; set; }
    /// <summary>Geplanter Ausführungszeitraum des Gewerks in diesem Raum.</summary>
    [Feld("Stamm")] public DateOnly? SollBeginn { get; set; }
    [Feld("Stamm")] public DateOnly? SollEnde { get; set; }
    [Feld("Stamm", Kopierbar = false)] public DateOnly? AusgefuehrtAm { get; set; }
    /// <summary>Personen trägt der Dienst ein, nicht die Oberfläche.</summary>
    [Feld("Stamm", Kopierbar = false)] public string? AusgefuehrtVon { get; set; }
    [Feld("Stamm", Kopierbar = false)] public DateOnly? AbgenommenAm { get; set; }
    [Feld("Stamm", Kopierbar = false)] public string? AbgenommenVon { get; set; }
    /// <summary>Begründung der letzten Rücknahme einer Abnahme.</summary>
    [Feld("Stamm", Mehrzeilig = true, Laenge = 1000, Kopierbar = false)] public string? Ruecknahmegrund { get; set; }
}

[Datensatzart(Fachbereich.Alle)]
public class Mangel : Datensatz, IGewerkteil
{
    /// <summary>Vom Dienst aus dem Raum bestimmt, damit die Nummer je Projekt eindeutig ist.</summary>
    public int ProjektId { get; set; }
    public int RaumId { get; set; }
    public Raum? Raum { get; set; }
    /// <summary>Laufende Nummer je Projekt, vergibt der Dienst. Nummern gelöschter Mängel werden nicht wieder verwendet.</summary>
    [Feld("Kennung", Kopierbar = false)] public int Nummer { get; set; }
    [Feld("Stamm", Pflicht = true, Katalog = "Gewerk")] public string Gewerk { get; set; } = "";
    [Feld("Stamm", Pflicht = true, Mehrzeilig = true, Laenge = 2000, Kopierbar = false)] public string Beschreibung { get; set; } = "";
    /// <summary>Ein offener wesentlicher Mangel verhindert die Abnahme.</summary>
    [Feld("Stamm")] public bool Wesentlich { get; set; }
    [Feld("Stamm")] public string? Firma { get; set; }
    [Feld("Stamm")] public DateOnly? Frist { get; set; }
    [Feld("Stand")] public Mangelstatus Status { get; set; }
    public List<Anhang> Fotos { get; set; } = [];
}

/// <summary>Letzte vergebene Mangelnummer. Eigene Tabelle, damit das Speichern eines Projekts sie nicht zurücksetzt.</summary>
public class Nummernkreis
{
    public int ProjektId { get; set; }
    public int Letzte { get; set; }
}

/// <summary>
/// Antwort auf einen Prüfpunkt. Der Wortlaut wird mitgespeichert, damit spätere Änderungen der Vorlage alte Nachweise nicht verändern.
/// </summary>
[Datensatzart(Fachbereich.Alle)]
public class Pruefergebnis : Datensatz, IGewerkteil
{
    public int RaumId { get; set; }
    public Raum? Raum { get; set; }
    [Feld("Stamm", Pflicht = true, Katalog = "Gewerk", Kopierbar = false)] public string Gewerk { get; set; } = "";
    [Feld("Stamm", Pflicht = true, Kopierbar = false)] public string Pruefpunkt { get; set; } = "";
    [Feld("Stamm", Laenge = 200, Kopierbar = false)] public string TextDe { get; set; } = "";
    [Feld("Stamm", Laenge = 200, Kopierbar = false)] public string? TextEn { get; set; }
    [Feld("Stamm", Laenge = 200, Kopierbar = false)] public string? TextEs { get; set; }
    [Feld("Stamm", Laenge = 200, Kopierbar = false)] public string? TextFr { get; set; }
    [Feld("Stamm")] public Ergebnis Ergebnis { get; set; }
    [Feld("Stamm", Laenge = 500)] public string? Bemerkung { get; set; }

    public string Text(string sprache) => sprache switch { "en" => TextEn, "es" => TextEs, "fr" => TextFr, _ => null } is { Length: > 0 } t ? t : TextDe;
}
