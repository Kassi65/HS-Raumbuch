namespace HubeSoft.Raumbuch.Modell;

/// <summary>Eingefrorene Mengen und Kosten eines Projekts. Damit lässt sich die Entwicklung zwischen zwei Zeitpunkten vergleichen.</summary>
public class Projektstand
{
    public int Id { get; set; }
    public int ProjektId { get; set; }
    public DateTime ZeitUtc { get; set; }
    public string Benutzer { get; set; } = "";
    /// <summary>null = vom Programm selbst gespeichert; solche Stände werden später ausgedünnt.</summary>
    public string? Name { get; set; }
    public int Raeume { get; set; }
    public decimal Flaeche { get; set; }
    /// <summary>Beträge verlassen den Dienst nur mit Kostenrecht.</summary>
    public decimal? Einzelkosten { get; set; }
    public decimal? Netto { get; set; }
    public decimal? Brutto { get; set; }
    public ProjektstandInhalt? Inhalt { get; set; }
}

/// <summary>Einzelwerte in eigener Tabelle, damit die Übersicht der Stände sie nicht mitlädt.</summary>
public class ProjektstandInhalt
{
    public int ProjektstandId { get; set; }
    /// <summary>JSON, mit Brotli gepackt.</summary>
    public byte[] Daten { get; set; } = [];
}
