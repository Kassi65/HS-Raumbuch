using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Fachlogik;

public enum Anforderungsart { Mindestens, Hoechstens, Muss }

/// <summary>Woher das geltende Soll stammt, zugleich die Rangfolge.</summary>
public enum Sollherkunft { Raum, Bedarf, Raumtyp }

/// <summary>Offen heißt: Es gibt noch keinen Istwert, der sich vergleichen ließe.</summary>
public enum Erfuellung { Erfuellt, Abweichung, Offen }

/// <summary>Ein Sollfeld (gleich benannt an Raum und Raumtyp) und der Istwert, gegen den es geprüft wird.</summary>
public sealed record Anforderung(string Feld, Anforderungsart Art, Func<Raum, object?> Ist);

/// <summary>Geltendes Soll eines Raums mit Istwert und Ergebnis.</summary>
public sealed record Sollzeile(Anforderung Anforderung, object Soll, Sollherkunft Herkunft, object? Ist, Erfuellung Zustand)
{
    public string Feld => Anforderung.Feld;
    public FeldAttribute Angaben => Modell.Feld.Von(typeof(Raumtyp), Feld).Angaben;
    public string Titel => Texte.Feld(typeof(Raumtyp), Feld);
}

/// <summary>Soll-Ist-Vergleich eines Raums. Ein neues Sollfeld braucht nur Eigenschaften an Raum und Raumtyp und einen Eintrag in <see cref="Anforderungen"/>.</summary>
public static class SollIst
{
    public static readonly IReadOnlyList<Anforderung> Anforderungen =
    [
        new(nameof(Raumtyp.MinFlaeche), Anforderungsart.Mindestens, r => r.Flaeche),
        new(nameof(Raumtyp.MinHoeheMm), Anforderungsart.Mindestens, r => r.HoeheMm),
        new(nameof(Raumtyp.MinTempWinter), Anforderungsart.Mindestens, r => r.TempWinter),
        new(nameof(Raumtyp.MaxTempSommer), Anforderungsart.Hoechstens, r => r.TempSommer),
        new(nameof(Raumtyp.MinFeuchte), Anforderungsart.Mindestens, r => r.Feuchte),
        new(nameof(Raumtyp.MaxFeuchte), Anforderungsart.Hoechstens, r => r.Feuchte),
        new(nameof(Raumtyp.MussKuehlung), Anforderungsart.Muss, r => r.Kuehlung),
        new(nameof(Raumtyp.MinLuftwechsel), Anforderungsart.Mindestens, r => Berechnung.Luftwechsel(r)),
        new(nameof(Raumtyp.MinSchalldaemmung), Anforderungsart.Mindestens, r => r.Schalldaemmung),
        new(nameof(Raumtyp.MaxSchallpegel), Anforderungsart.Hoechstens, r => r.Schallpegel),
        new(nameof(Raumtyp.MaxNachhallzeit), Anforderungsart.Hoechstens, r => r.Nachhallzeit),
        new(nameof(Raumtyp.MinBeleuchtung), Anforderungsart.Mindestens, r => Beleuchtungsstaerke(r)),
        new(nameof(Raumtyp.MinSteckdosen), Anforderungsart.Mindestens, r => Steckdosen(r)),
        new(nameof(Raumtyp.MinDatenanschluesse), Anforderungsart.Mindestens, r => Datenanschluesse(r)),
        new(nameof(Raumtyp.MussBarrierefrei), Anforderungsart.Muss, r => r.Barrierefrei)
    ];

    /// <summary>Alle Anforderungen, die für den Raum gelten: eigenes Soll des Raums vor Bedarf (nur Fläche) vor Raumtyp.</summary>
    public static List<Sollzeile> Vergleichen(Raum r, Projekt p)
    {
        var typ = p.Raumtypen.FirstOrDefault(t => t.Id == r.RaumtypId) ?? (r.Raumtyp?.Id == r.RaumtypId ? r.Raumtyp : null);
        var bedarf = Bedarfsrechnung.BedarfFuer(p, r.RaumtypId, r.GebaeudeId)?.SollFlaeche;
        var l = new List<Sollzeile>();
        foreach (var a in Anforderungen)
        {
            (object? Wert, Sollherkunft Herkunft) soll = Feld.Von(typeof(Raum), a.Feld).Lesen(r) is { } eigen ? (eigen, Sollherkunft.Raum)
                : a.Feld == nameof(Raumtyp.MinFlaeche) && bedarf is { } b ? (b, Sollherkunft.Bedarf)
                : (typ is null ? null : Feld.Von(typeof(Raumtyp), a.Feld).Lesen(typ), Sollherkunft.Raumtyp);
            if (soll.Wert is null or false) continue; // „nicht gefordert“ ist keine Anforderung
            var ist = a.Ist(r);
            var zustand = ist is null ? Erfuellung.Offen : (a.Art switch
            {
                Anforderungsart.Muss => ist is true,
                Anforderungsart.Mindestens => Convert.ToDecimal(ist) >= Convert.ToDecimal(soll.Wert),
                _ => Convert.ToDecimal(ist) <= Convert.ToDecimal(soll.Wert)
            }) ? Erfuellung.Erfuellt : Erfuellung.Abweichung;
            l.Add(new(a, soll.Wert, soll.Herkunft, ist, zustand));
        }
        return l;
    }

    /// <summary>Titel der Anforderungen in einem Zustand, für Listen.</summary>
    public static string Titel(Raum r, Projekt p, Erfuellung zustand) => string.Join(", ", Vergleichen(r, p).Where(z => z.Zustand == zustand).Select(z => z.Titel));

    // Ohne erfasste Teile ist nichts bekannt (null), nicht „keine vorhanden“
    public static int? Steckdosen(Raum r) => r.Elektroanschluesse.Count == 0 ? null : r.Elektroanschluesse.Sum(Steckdosen);
    public static int? Datenanschluesse(Raum r) => r.Datenanschluesse.Count == 0 ? null : r.Datenanschluesse.Sum(d => d.Anzahl);
    public static int? Beleuchtungsstaerke(Raum r) => r.Leuchten.Max(l => l.Beleuchtungsstaerke);

    /// <summary>Doppelsteckdosen zählen zweifach.</summary>
    private static int Steckdosen(Elektroanschluss e) => e.Art switch
    {
        "Doppel-Steckdose" or "Doppel-Steckdose (EDV)" => 2 * e.Anzahl,
        "Einfach-Steckdose" => e.Anzahl,
        _ => 0
    };
}
