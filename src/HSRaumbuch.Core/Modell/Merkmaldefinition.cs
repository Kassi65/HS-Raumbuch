namespace HubeSoft.Raumbuch.Modell;

public enum Merkmalart { Text, Zahl, JaNein, Auswahl }

/// <summary>Wie der Istwert des Raums mit dem Soll des Raumtyps verglichen wird. Keiner = der Raumtyp hat dafür kein Feld.</summary>
public enum Merkmalvergleich { Keiner, Mindestens, Hoechstens, Gleich }

/// <summary>Trägt Werte eigener Merkmale: am Raum das Ist, an Raumeinheit und Raumtyp das Soll, siehe <see cref="Fachlogik.Eigenmerkmale"/>.</summary>
public interface IMerkmaltraeger { string? Zusatzwerte { get; set; } }

/// <summary>
/// Eigenes Merkmal eines Projekts für Räume. Die Kennung steht in den gespeicherten Werten, in Excel-Vorlagen, JSON und Verlauf
/// und bleibt deshalb unveränderlich. Name und Auswahlwerte gibt es nur in der Sprache des Projektteams.
/// </summary>
[Datensatzart(Fachbereich.Keiner)]
public class Merkmaldefinition : Datensatz
{
    public int ProjektId { get; set; }
    public Projekt? Projekt { get; set; }
    [Feld("Stamm", Pflicht = true)] public string Name { get; set; } = "";
    [Feld("Stamm", Laenge = 40, Kopierbar = false)] public string Kennung { get; set; } = "";
    [Feld("Stamm")] public Merkmalart Art { get; set; }
    [Feld("Stamm", Laenge = 20)] public string? Einheit { get; set; }
    /// <summary>Wer den Wert am Raum ändern darf.</summary>
    [Feld("Stamm")] public Fachbereich Fach { get; set; } = Fachbereich.Architektur;
    [Feld("Stamm")] public Merkmalvergleich Vergleich { get; set; }
    [Feld("Stamm", Min = 0, Max = 10000)] public int? Reihenfolge { get; set; }
    /// <summary>Stillgelegte Merkmale erscheinen nirgends mehr, ihre Werte bleiben gespeichert.</summary>
    [Feld("Stamm")] public bool Aktiv { get; set; } = true;
    /// <summary>Ein Wert je Zeile, nur bei der Art „Auswahl“.</summary>
    [Feld("Stamm", Mehrzeilig = true, Laenge = 4000)] public string? Auswahlwerte { get; set; }
    [Feld("IfcZiel")] public string? IfcSatz { get; set; }
    [Feld("IfcZiel")] public string? IfcName { get; set; }

    public IReadOnlyList<string> Auswahl => Art == Merkmalart.Auswahl ? [.. (Auswahlwerte ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct()] : [];
}
