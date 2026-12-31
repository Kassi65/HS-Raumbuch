namespace HubeSoft.Raumbuch.Modell;

[Datensatzart(Fachbereich.ELT)]
public class Leuchte : Datensatz, IRaumteil, IGekennzeichnet
{
    public int RaumId { get; set; }
    public Raum? Raum { get; set; }
    [Feld("Stamm", Pflicht = true, Katalog = "Leuchtentyp")] public string Art { get; set; } = "";
    [Feld("Stamm", Min = 1, Max = 10000)] public int Anzahl { get; set; } = 1;
    [Feld("Stamm", Einheit = "lx", Min = 0, Max = 100000)] public int? Beleuchtungsstaerke { get; set; }
    [Feld("Stamm", Katalog = "Montage")] public string? Montage { get; set; }
    [Feld("Stamm", Katalog = "Leuchtmittel")] public string? Leuchtmittel { get; set; }
    [Feld("Stamm", Min = 0, Max = 100)] public int? LeuchtmittelAnzahl { get; set; }
    [Feld("Stamm", Einheit = "W", Min = 0, Max = 100000)] public int? LeistungJeLeuchtmittel { get; set; }
    [Feld("Stamm", Katalog = "Schutzart")] public string? Schutzart { get; set; }
    [Feld("Stamm", Mehrzeilig = true, Laenge = 2000)] public string? Bemerkung { get; set; }
    [Feld("Kennzeichen", Kopierbar = false)] public string? Kennzeichen { get; set; }
    [Feld("Kennzeichen", Laenge = 60)] public string? Klasse { get; set; }
}

[Datensatzart(Fachbereich.ELT)]
public class Elektroanschluss : Datensatz, IRaumteil, IGekennzeichnet
{
    public int RaumId { get; set; }
    public Raum? Raum { get; set; }
    [Feld("Stamm", Pflicht = true, Katalog = "Elektroanschluss")] public string Art { get; set; } = "";
    [Feld("Stamm", Min = 1, Max = 10000)] public int Anzahl { get; set; } = 1;
    [Feld("Stamm", Katalog = "Elektromontage")] public string? Montage { get; set; }
    [Feld("Stamm", Katalog = "Schutzart")] public string? Schutzart { get; set; }
    [Feld("Stamm", Einheit = "V", Min = 0, Max = 100000)] public int? Spannung { get; set; }
    [Feld("Stamm", Katalog = "Stromversorgung")] public string? Stromversorgung { get; set; }
    [Feld("Stamm", Mehrzeilig = true, Laenge = 2000)] public string? Bemerkung { get; set; }
    [Feld("Kennzeichen", Kopierbar = false)] public string? Kennzeichen { get; set; }
    [Feld("Kennzeichen", Laenge = 60)] public string? Klasse { get; set; }
}

/// <summary>Daten- und Fernmeldeanschluss (im Altprogramm „FM-Anschluss“).</summary>
[Datensatzart(Fachbereich.ELT)]
public class Datenanschluss : Datensatz, IRaumteil, IGekennzeichnet
{
    public int RaumId { get; set; }
    public Raum? Raum { get; set; }
    [Feld("Stamm", Pflicht = true, Katalog = "Datenanschluss")] public string Art { get; set; } = "";
    [Feld("Stamm", Min = 1, Max = 10000)] public int Anzahl { get; set; } = 1;
    [Feld("Stamm", Katalog = "Elektromontage")] public string? Montage { get; set; }
    [Feld("Stamm")] public string? Netz { get; set; }
    [Feld("Stamm", Mehrzeilig = true, Laenge = 2000)] public string? Bemerkung { get; set; }
    [Feld("Kennzeichen", Kopierbar = false)] public string? Kennzeichen { get; set; }
    [Feld("Kennzeichen", Laenge = 60)] public string? Klasse { get; set; }
}

[Datensatzart(Fachbereich.ELT)]
public class Brandmelder : Datensatz, IRaumteil, IWartbar, IGekennzeichnet
{
    public int RaumId { get; set; }
    public Raum? Raum { get; set; }
    [Feld("Stamm", Pflicht = true, Katalog = "Brandmelder")] public string Art { get; set; } = "";
    [Feld("Stamm", Min = 1, Max = 10000)] public int Anzahl { get; set; } = 1;
    [Feld("Stamm")] public DateOnly? InBetriebAb { get; set; }
    [Feld("Stamm", Einheit = "d", Min = 1, Max = 3650)] public int? WartungsintervallTage { get; set; }
    [Feld("Stamm", Mehrzeilig = true, Laenge = 2000)] public string? Bemerkung { get; set; }
    [Feld("Kennzeichen", Kopierbar = false)] public string? Kennzeichen { get; set; }
    [Feld("Kennzeichen", Laenge = 60)] public string? Klasse { get; set; }
    public List<Wartung> Wartungen { get; set; } = [];
}

[Datensatzart(Fachbereich.HLS)]
public class Entwaesserung : Datensatz, IRaumteil, IGekennzeichnet
{
    public int RaumId { get; set; }
    public Raum? Raum { get; set; }
    [Feld("Stamm", Pflicht = true, Katalog = "Entwaesserung")] public string Art { get; set; } = "";
    [Feld("Stamm", Min = 1, Max = 1000)] public int Anzahl { get; set; } = 1;
    [Feld("Stamm", Laenge = 20)] public string? Nennweite { get; set; }
    [Feld("Stamm", Einheit = "mm", Min = 0, Max = 1000000)] public int? LaengeMm { get; set; }
    [Feld("Stamm", Einheit = "mm", Min = 0, Max = 100000)] public int? BreiteMm { get; set; }
    [Feld("Stamm", Einheit = "mm", Min = 0, Max = 100000)] public int? DurchmesserMm { get; set; }
    [Feld("Stamm")] public string? Hersteller { get; set; }
    [Feld("Stamm")] public string? Material { get; set; }
    [Feld("Stamm", Mehrzeilig = true, Laenge = 2000)] public string? Bemerkung { get; set; }
    [Feld("Kennzeichen", Kopierbar = false)] public string? Kennzeichen { get; set; }
    [Feld("Kennzeichen", Laenge = 60)] public string? Klasse { get; set; }
}

/// <summary>Trinkwasser-Entnahmestelle mit Spülplan (Hygiene, angelehnt an VDI 6023).</summary>
[Datensatzart(Fachbereich.HLS | Fachbereich.Labor)]
public class Entnahmestelle : Datensatz, IRaumteil, IGekennzeichnet
{
    public int RaumId { get; set; }
    public Raum? Raum { get; set; }
    [Feld("Stamm", Pflicht = true, Katalog = "Entnahmestelle")] public string Art { get; set; } = "";
    [Feld("Stamm", Min = 1, Max = 1000)] public int Anzahl { get; set; } = 1;
    [Feld("Stamm")] public bool? Warmwasser { get; set; }
    [Feld("Stamm", Einheit = "d", Min = 1, Max = 365)] public int? SpuelintervallTage { get; set; }
    [Feld("Stamm", Kopierbar = false)] public DateOnly? LetzteSpuelung { get; set; }
    [Feld("Stamm", Mehrzeilig = true, Laenge = 2000)] public string? Bemerkung { get; set; }
    [Feld("Kennzeichen", Kopierbar = false)] public string? Kennzeichen { get; set; }
    [Feld("Kennzeichen", Laenge = 60)] public string? Klasse { get; set; }
}

/// <summary>Steht entweder in einem Raum oder gehört zu einer Raumeinheit, nie zu beiden.</summary>
[Datensatzart(Fachbereich.Labor)]
public class Ausstattung : Datensatz, IWartbar, IGekennzeichnet
{
    public int? RaumId { get; set; }
    public Raum? Raum { get; set; }
    public int? RaumeinheitId { get; set; }
    public Raumeinheit? Raumeinheit { get; set; }
    [Feld("Stamm", Pflicht = true)] public string Bezeichnung { get; set; } = "";
    [Feld("Stamm", Min = 1, Max = 10000)] public int Anzahl { get; set; } = 1;
    [Feld("Stamm")] public string? Hersteller { get; set; }
    [Feld("Stamm")] public string? Typ { get; set; }
    [Feld("Stamm", Kopierbar = false)] public string? Inventarnummer { get; set; }
    [Feld("Stamm", Kopierbar = false)] public string? Seriennummer { get; set; }
    [Feld("Stamm")] public DateOnly? InBetriebAb { get; set; }
    [Feld("Stamm")] public DateOnly? Stilllegung { get; set; }
    [Feld("Stamm", Einheit = "W", Min = 0, Max = 10000000)] public int? Leistung { get; set; }
    [Feld("Stamm", Einheit = "d", Min = 1, Max = 3650)] public int? WartungsintervallTage { get; set; }
    [Feld("Stamm", Mehrzeilig = true, Laenge = 2000)] public string? Bemerkung { get; set; }
    [Feld("Kennzeichen", Kopierbar = false)] public string? Kennzeichen { get; set; }
    [Feld("Kennzeichen", Laenge = 60)] public string? Klasse { get; set; }
    public List<Wartung> Wartungen { get; set; } = [];
}

/// <summary>Erledigte Wartung an genau einem Bauteil. Ändern darf sie, wer das Bauteil ändern darf.</summary>
[Datensatzart(Fachbereich.Alle)]
public class Wartung : Datensatz
{
    public int? AusstattungId { get; set; }
    public Ausstattung? Ausstattung { get; set; }
    public int? HeizkoerperId { get; set; }
    public Heizkoerper? Heizkoerper { get; set; }
    public int? TuerId { get; set; }
    public Tuer? Tuer { get; set; }
    public int? BrandmelderId { get; set; }
    public Brandmelder? Brandmelder { get; set; }
    public Datensatz? Bauteil => (Datensatz?)Ausstattung ?? Heizkoerper ?? (Datensatz?)Tuer ?? Brandmelder;
    public Type Bauteilart => HeizkoerperId is not null || Heizkoerper is not null ? typeof(Heizkoerper) : TuerId is not null || Tuer is not null ? typeof(Tuer)
        : BrandmelderId is not null || Brandmelder is not null ? typeof(Brandmelder) : typeof(Ausstattung);

    public static Wartung Fuer(Datensatz bauteil) => bauteil switch
    {
        Heizkoerper h => new() { HeizkoerperId = h.Id }, Tuer t => new() { TuerId = t.Id }, Brandmelder b => new() { BrandmelderId = b.Id }, _ => new() { AusstattungId = bauteil.Id }
    };
    [Feld("Stamm", Pflicht = true)] public DateOnly Datum { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    [Feld("Stamm", Pflicht = true, Laenge = 255)] public string Beschreibung { get; set; } = "";
    [Feld("Stamm")] public string? Firma { get; set; }
    [Feld("Stamm")] public string? Verantwortlich { get; set; }
    [Feld("Stamm", Einheit = "€", Min = 0, Max = 100000000, Kosten = true)] public decimal? Kosten { get; set; }
}

[Datensatzart(Fachbereich.Alle)]
public class Anhang : Datensatz, IRaumteil
{
    public int RaumId { get; set; }
    public Raum? Raum { get; set; }
    [Feld("Stamm", Pflicht = true, Laenge = 200)] public string Dateiname { get; set; } = "";
    [Feld("Stamm", Laenge = 255)] public string? Beschreibung { get; set; }
    /// <summary>Foto zu einem Mangel desselben Raums.</summary>
    public int? MangelId { get; set; }
    public Mangel? Mangel { get; set; }
    public string Inhaltstyp { get; set; } = "application/octet-stream";
    public long Groesse { get; set; }
    /// <summary>Inhalt liegt in einer eigenen Tabelle, damit Listen ihn nicht mitladen.</summary>
    public AnhangInhalt? Inhalt { get; set; }
}

public class AnhangInhalt
{
    public int AnhangId { get; set; }
    public byte[] Daten { get; set; } = [];
}
