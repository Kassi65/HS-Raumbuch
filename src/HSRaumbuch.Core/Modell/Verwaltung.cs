namespace HubeSoft.Raumbuch.Modell;

/// <summary>Auswahlwert. Gespeichert wird in den Fachdaten der Schlüssel, angezeigt der Text der gewählten Sprache.</summary>
[Datensatzart(Fachbereich.Keiner)]
public class Katalogeintrag : Datensatz
{
    public string Art { get; set; } = "";
    [Feld("Stamm", Pflicht = true, Laenge = 60)] public string Schluessel { get; set; } = "";
    [Feld("Stamm", Pflicht = true, Laenge = 200)] public string TextDe { get; set; } = "";
    [Feld("Stamm", Laenge = 200)] public string? TextEn { get; set; }
    [Feld("Stamm", Laenge = 200)] public string? TextEs { get; set; }
    [Feld("Stamm", Laenge = 200)] public string? TextFr { get; set; }
    [Feld("Stamm", Min = 0, Max = 100000)] public int Sortierung { get; set; }
    [Feld("Stamm")] public bool Aktiv { get; set; } = true;
    /// <summary>Nur bei Gewerken: Fachbereich, der Stand und Mängel melden darf.</summary>
    [Feld("Zustaendig")] public Fachbereich? Fach { get; set; }
    /// <summary>Nur bei Prüfpunkten: Gewerk, zu dessen Checkliste der Punkt gehört.</summary>
    [Feld("Checkliste", Katalog = "Gewerk")] public string? Gewerk { get; set; }

    /// <summary>Feldgruppen, die für eine Katalogart gelten.</summary>
    public static string[] Gruppen(string art) => art switch { "Gewerk" => ["Stamm", "Zustaendig"], "Pruefpunkt" => ["Stamm", "Checkliste"], _ => ["Stamm"] };

    public string Text(string sprache) => sprache switch { "en" => TextEn, "es" => TextEs, "fr" => TextFr, _ => null } is { Length: > 0 } t ? t : TextDe;
}

/// <summary>Heizkörper aus einem Herstellerdatensatz nach VDI 3805 Blatt 6.</summary>
public class VdiHeizkoerper
{
    public int Id { get; set; }
    public string Firma { get; set; } = "";
    public string? Stand { get; set; }
    public string? Art { get; set; }
    public string? Serie { get; set; }
    public string? Typ { get; set; }
    public string? Kennung { get; set; }
    public int? BauhoeheMm { get; set; }
    public int? BautiefeMm { get; set; }
    public int? BaulaengeMm { get; set; }
    public decimal? Normwaerme { get; set; }
    public decimal? Exponent { get; set; }
    public decimal? Anstrichflaeche { get; set; }
}

/// <summary>Als Zahl gespeichert: neue Rollen nur hinten anfügen.</summary>
public enum Rolle { Lesen, Planung, Verwaltung, Bauleitung }

public class Projektrolle
{
    public int Id { get; set; }
    public string BenutzerId { get; set; } = "";
    public int ProjektId { get; set; }
    public Rolle Rolle { get; set; }
    public Fachbereich Fachbereiche { get; set; } = Fachbereich.Alle;
    /// <summary>Darf Preise und Kosten sehen. Die Verwaltung darf es immer.</summary>
    public bool Kosten { get; set; }
}

public enum Aktion { Angelegt, Geaendert, Geloescht }

/// <summary>Eine Zeile je geändertem Feld. Wird nie geändert oder gelöscht.</summary>
public class Protokolleintrag
{
    public long Id { get; set; }
    public DateTime ZeitUtc { get; set; }
    public string Benutzer { get; set; } = "";
    public int? ProjektId { get; set; }
    public int? RaumId { get; set; }
    public string Art { get; set; } = "";
    public int DatensatzId { get; set; }
    public string Titel { get; set; } = "";
    public Aktion Aktion { get; set; }
    public string? Feld { get; set; }
    public string? Alt { get; set; }
    public string? Neu { get; set; }
}

/// <summary>Gespeicherte Listenansicht (Filter und Spalten), im Altprogramm „Reports“.</summary>
public class Berichtsvorlage
{
    public int Id { get; set; }
    public int ProjektId { get; set; }
    public string Name { get; set; } = "";
    public string Liste { get; set; } = "";
    /// <summary>Spalten durch Komma getrennt.</summary>
    public string Spalten { get; set; } = "";
    /// <summary>Filter als JSON (Spalte → Suchtext).</summary>
    public string Filter { get; set; } = "{}";
}
