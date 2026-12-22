using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Fachlogik;

/// <summary>Abzugsgrenzen des Projekts. Abgezogen wird nur, was die Grenze überschreitet.</summary>
public readonly record struct Abzugsregel(decimal FlaecheM2, decimal LaengeM)
{
    public static Abzugsregel Von(Projekt? p) => p is null ? new(2.5m, 1m) : new(p.AbzugFlaeche, p.AbzugLaenge);
}

/// <summary>Alle abgeleiteten Werte. Sie werden nie gespeichert und können daher nicht veralten.</summary>
public static class Berechnung
{
    public static decimal? FlaecheM2(int? aMm, int? bMm) => aMm is { } a && bMm is { } b ? a / 1000m * (b / 1000m) : null;

    public static decimal? Volumen(Raum r) => r.Flaeche is { } f && r.HoeheMm is { } h ? f * h / 1000m : null;

    /// <summary>Luftwechsel 1/h: eingegeben oder aus Zuluft und Volumen berechnet.</summary>
    public static decimal? Luftwechsel(Raum r) => r.Luftvorgabe == Luftvorgabe.Luftwechsel ? r.Luftwechsel
        : r.Zuluft is { } z && Volumen(r) is > 0 and { } v ? Math.Round(z / v, 2, MidpointRounding.AwayFromZero) : null;

    /// <summary>Zuluft m³/h: eingegeben oder aus Luftwechsel und Volumen berechnet.</summary>
    public static decimal? Zuluft(Raum r) => r.Luftvorgabe == Luftvorgabe.Volumenstrom ? r.Zuluft
        : r.Luftwechsel is { } n && Volumen(r) is > 0 and { } v ? Math.Round(n * v, 1, MidpointRounding.AwayFromZero) : null;

    /// <summary>Zuluft minus Abluft; positiv bedeutet Überströmung nach außen.</summary>
    public static decimal? Luftbilanz(Raum r) => Zuluft(r) is { } z && r.Abluft is { } a ? z - a : null;

    public static decimal? WandflaecheBrutto(Wand w) => FlaecheM2(w.LaengeMm, w.HoeheMm);

    /// <summary>Jede Öffnung (Fenster und Türseite) wird einzeln gegen die Grenze geprüft.</summary>
    public static decimal WandflaecheAbzug(Wand w, Abzugsregel regel) =>
        w.Fenster.Select(f => FlaecheM2(f.BreiteMm, f.HoeheMm))
         .Concat(w.Tuerseiten.Select(s => FlaecheM2(s.Tuer?.BreiteMm, s.Tuer?.HoeheMm)))
         .Where(m => m > regel.FlaecheM2).Sum() ?? 0;

    public static decimal? WandflaecheNetto(Wand w, Abzugsregel regel) =>
        WandflaecheBrutto(w) is { } b ? Math.Max(0, b - WandflaecheAbzug(w, regel)) : null;

    public static decimal UmfangBrutto(Raum r) => r.Waende.Sum(w => w.LaengeMm ?? 0) / 1000m;

    /// <summary>Umfang für Sockelleisten. Jede Türseite zählt einzeln, auch bei gleichen Breiten.</summary>
    public static decimal UmfangNetto(Raum r, Abzugsregel regel) => Math.Max(0, UmfangBrutto(r) -
        r.Waende.SelectMany(w => w.Tuerseiten).Select(s => (s.Tuer?.BreiteMm ?? 0) / 1000m).Where(b => b > regel.LaengeM).Sum());

    public static decimal? Fensterflaeche(Fenster f) => FlaecheM2(f.BreiteMm, f.HoeheMm);
    public static int Heizleistung(Raum r) => r.Waende.SelectMany(w => w.Heizkoerper).Sum(h => h.Leistung ?? 0);
    public static int Beleuchtungsleistung(Leuchte l) => l.Anzahl * (l.LeuchtmittelAnzahl ?? 0) * (l.LeistungJeLeuchtmittel ?? 0);

    public static DateOnly? NaechsteSpuelung(Entnahmestelle e) =>
        e.SpuelintervallTage is { } t && e.LetzteSpuelung is { } l ? l.AddDays(t) : null;

    /// <summary>Fällig ist auch eine Entnahmestelle mit Intervall, die noch nie gespült wurde.</summary>
    public static bool SpuelungFaellig(Entnahmestelle e, DateOnly heute) =>
        e.SpuelintervallTage is not null && (NaechsteSpuelung(e) is not { } n || n <= heute);

    /// <summary>Ab der letzten Wartung, sonst ab Inbetriebnahme. Nach der Stilllegung wird nicht mehr gewartet.</summary>
    public static DateOnly? NaechsteWartung(IWartbar a) =>
        a.WartungsintervallTage is { } t && (a.Wartungen.Count > 0 ? a.Wartungen.Max(w => w.Datum) : a.InBetriebAb)?.AddDays(t) is { } n && !(a.Stilllegung <= n) ? n : null;
}
