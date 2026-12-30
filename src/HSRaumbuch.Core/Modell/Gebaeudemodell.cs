namespace HubeSoft.Raumbuch.Modell;

/// <summary>Abgelegtes IFC-Modell für die Modellansicht. Die Datei liegt gepackt im Datenordner, nicht in der Datenbank.</summary>
public class Gebaeudemodell
{
    public int Id { get; set; }
    public int ProjektId { get; set; }
    public string Dateiname { get; set; } = "";
    /// <summary>Name der Datei in der Ablage (GUID, 32 Zeichen). Jede Fassung bekommt einen neuen.</summary>
    public string Kennung { get; set; } = "";
    /// <summary>Größe in Byte, entpackt.</summary>
    public long Groesse { get; set; }
    public DateTime ZeitUtc { get; set; }
    public string Benutzer { get; set; } = "";
}
