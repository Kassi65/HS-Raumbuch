using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Fachlogik;

public enum Anforderungsart { Mindestens, Hoechstens, Muss, Gleich }

/// <summary>Woher das geltende Soll stammt, zugleich die Rangfolge.</summary>
public enum Sollherkunft { Raum, Raumeinheit, Bedarf, Raumtyp }

/// <summary>Offen heißt: Es gibt noch keinen Istwert, der sich vergleichen ließe.</summary>
public enum Erfuellung { Erfuellt, Abweichung, Offen }

/// <summary>Ein Sollfeld (gleich benannt an Raum, Raumeinheit und Raumtyp) und der Istwert, gegen den es geprüft wird.</summary>
public sealed record Anforderung(string Feld, Anforderungsart Art, Func<Raum, object?> Ist);

/// <summary>Geltendes Soll eines Raums mit Istwert und Ergebnis.</summary>
public sealed record Sollzeile(Anforderung Anforderung, Feld Sollfeld, object Soll, Sollherkunft Herkunft, object? Ist, Erfuellung Zustand)
{
    public string Feld => Anforderung.Feld;
    public FeldAttribute Angaben => Sollfeld.Angaben;
    public string Titel => Sollfeld.Titel(typeof(Raumtyp));
    /// <summary>Sollwert, bei Katalogfeldern der Text statt des Schlüssels.</summary>
    public string SollText(Werte w) => w.Text(Soll, Angaben.Katalog, Angaben.Nachkomma);
    /// <summary>Istwert; leer, wenn er noch fehlt.</summary>
    public string IstText(Werte w) => w.Text(Ist, Angaben.Katalog, Angaben.Nachkomma);
}

/// <summary>Soll-Ist-Vergleich eines Raums. Ein neues Sollfeld braucht nur Eigenschaften an Raum, Raumeinheit und Raumtyp und einen Eintrag in <see cref="Anforderungen"/>.</summary>
public static class SollIst
{
    /// <summary>Katalogwert, der „nicht gefordert“ bedeutet.</summary>
    private const string Keine = "keine";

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
        new(nameof(Raumtyp.MussBarrierefrei), Anforderungsart.Muss, r => r.Barrierefrei),
        // Nur Gleichheit: Welche Klasse eine andere einschließt, entscheidet das Projektteam
        new(nameof(Raumtyp.SollBrandschutz), Anforderungsart.Gleich, r => r.Brandschutz)
    ];

    /// <summary>Alle Anforderungen, die für den Raum gelten: eigenes Soll des Raums vor Raumeinheit vor Bedarf (nur Fläche) vor Raumtyp. Eigene Merkmale haben ihr Soll an Raumeinheit und Raumtyp.</summary>
    public static List<Sollzeile> Vergleichen(Raum r, Projekt p)
    {
        var typ = p.Raumtypen.FirstOrDefault(t => t.Id == r.RaumtypId) ?? (r.Raumtyp?.Id == r.RaumtypId ? r.Raumtyp : null);
        var einheit = Raumeinheiten.Von(p, r);
        var bedarf = Bedarfsrechnung.BedarfFuer(p, r.RaumtypId, r.GebaeudeId)?.SollFlaeche;
        var l = new List<Sollzeile>();
        foreach (var a in Anforderungen)
        {
            (object? Wert, Sollherkunft Herkunft) soll = Feld.Von(typeof(Raum), a.Feld).Lesen(r) is { } eigen ? (eigen, Sollherkunft.Raum)
                : einheit is not null && Feld.Von(typeof(Raumeinheit)).FirstOrDefault(f => f.Name == a.Feld)?.Lesen(einheit) is { } gemeinsam ? (gemeinsam, Sollherkunft.Raumeinheit)
                : a.Feld == nameof(Raumtyp.MinFlaeche) && bedarf is { } b ? (b, Sollherkunft.Bedarf)
                : (typ is null ? null : Feld.Von(typeof(Raumtyp), a.Feld).Lesen(typ), Sollherkunft.Raumtyp);
            if (soll.Wert is null or false or Keine) continue; // „nicht gefordert“ ist keine Anforderung
            var ist = a.Ist(r);
            l.Add(new(a, Feld.Von(typeof(Raumtyp), a.Feld), soll.Wert, soll.Herkunft, ist, Zustand(a.Art, soll.Wert, ist)));
        }
        foreach (var f in Eigenmerkmale.Felder(p, typeof(Raumtyp)))
        {
            var (soll, herkunft) = einheit is not null && f.Lesen(einheit) is { } gemeinsam ? (gemeinsam, Sollherkunft.Raumeinheit) : (typ is null ? null : f.Lesen(typ), Sollherkunft.Raumtyp);
            if (soll is null) continue;
            var m = f.Merkmal!; var ist = Eigenmerkmale.Lesen(r, m.Kennung);
            var a = new Anforderung(f.Name, m.Vergleich switch { Merkmalvergleich.Mindestens => Anforderungsart.Mindestens, Merkmalvergleich.Hoechstens => Anforderungsart.Hoechstens, _ => Anforderungsart.Gleich }, x => Eigenmerkmale.Lesen(x, m.Kennung));
            l.Add(new(a, f, soll, herkunft, ist, Zustand(a.Art, soll, ist)));
        }
        return l;
    }

    /// <summary>Anforderungen, die nicht je Raum, sondern für die ganze Einheit gelten.</summary>
    public static List<Sollzeile> Vergleichen(Raumeinheit e)
    {
        var l = new List<Sollzeile>();
        void Dazu(string feld, Anforderungsart art, object? soll, object? ist)
        {
            if (soll is not (null or Keine)) l.Add(new(new(feld, art, _ => ist), Feld.Von(typeof(Raumeinheit), feld), soll, Sollherkunft.Raumeinheit, ist, Zustand(art, soll, ist)));
        }
        Dazu(nameof(e.SollRauchableitung), Anforderungsart.Gleich, e.SollRauchableitung, e.Rauchableitung);
        Dazu(nameof(e.MinRauchquerschnitt), Anforderungsart.Mindestens, e.MinRauchquerschnitt, e.Rauchquerschnitt);
        return l;
    }

    private static Erfuellung Zustand(Anforderungsart art, object soll, object? ist) => ist is null ? Erfuellung.Offen : (art switch
    {
        Anforderungsart.Muss => ist is true,
        Anforderungsart.Gleich => soll is string s ? s.Equals(ist as string, StringComparison.OrdinalIgnoreCase) : Equals(soll, ist),
        Anforderungsart.Mindestens => Convert.ToDecimal(ist) >= Convert.ToDecimal(soll),
        _ => Convert.ToDecimal(ist) <= Convert.ToDecimal(soll)
    }) ? Erfuellung.Erfuellt : Erfuellung.Abweichung;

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
