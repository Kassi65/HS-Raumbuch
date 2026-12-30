namespace HubeSoft.Raumbuch.Modell;

/// <summary>
/// Eingefrorenes Leistungsverzeichnis. Ordnungszahlen, Mengen und Texte bleiben so, wie die Bieter sie erhalten haben;
/// nur deshalb lässt sich ein Angebot später sicher zuordnen. Sichtbar nur mit Kostenrecht.
/// </summary>
public class Ausschreibung
{
    public int Id { get; set; }
    public int ProjektId { get; set; }
    public DateTime ZeitUtc { get; set; }
    public string Benutzer { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>Eindeutiger Schlüssel (GUID, 32 Zeichen), den der Bieter im Angebot zurückgibt.</summary>
    public string Kennung { get; set; } = "";
    public int Positionen { get; set; }
    public AusschreibungInhalt? Inhalt { get; set; }
}

/// <summary>Positionen in eigener Tabelle, damit die Übersicht sie nicht mitlädt.</summary>
public class AusschreibungInhalt
{
    public int AusschreibungId { get; set; }
    /// <summary>JSON, mit Brotli gepackt.</summary>
    public byte[] Daten { get; set; } = [];
}
