using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Ausgabe;

/// <summary>Ein Merkmal unabhängig vom IFC-Schema. Der Wert ist bool, int, decimal, DateOnly oder fertiger Text.</summary>
public sealed record IfcMerkmal(string Name, string Beschreibung, object Wert);

/// <summary>Eigenschaftssatz „HSRaumbuch_…“. <paramref name="Art"/> ist der Teil, aus dem mit der Id die GlobalId folgt.</summary>
/// <param name="Beschreibung">Kennzeichnet Sätze mit frei gewähltem Namen als eigene.</param>
public sealed record IfcSatz(string Art, string Name, IReadOnlyList<IfcMerkmal> Merkmale, string? Beschreibung = null);

/// <summary>
/// Bestimmt, welche eigenen Eigenschaften in IFC-Dateien stehen. Nicht Angegebenes fehlt, Kostenangaben kommen nie vor.
/// Die Namen sind sprachunabhängig, Beschreibung und Katalogtexte folgen der Sprache des Vorgangs.
/// </summary>
public static class IfcMerkmale
{
    public const string Vorsatz = "HSRaumbuch_", Herkunft = "HS-Raumbuch";

    /// <summary>Je Feldgruppe ein Satz. Das eigene Soll eines Raums steht nicht hier, sondern im geltenden Soll.</summary>
    public static IEnumerable<IfcSatz> Von(Projektdaten d, Datensatz satz, string art) =>
        from f in Feld.Von(satz.GetType())
        where !f.Angaben.Kosten && !(satz is Raum && f.Gruppe == "Soll")
        let w = f.Lesen(satz) where w is not (null or "")
        group new IfcMerkmal(f.Name, Beschreibung(Texte.Feld(satz.GetType(), f.Name), f.Angaben.Einheit), w is bool or int or decimal or DateOnly ? w : d.Werte.Text(f, w)) by f.Gruppe into g
        select new IfcSatz(art + g.Key, Vorsatz + g.Key, [.. g]);

    /// <param name="vergeben">Satznamen, die am Raum schon ein fremder Satz trägt. Diese Merkmale stehen dann im Satz „HSRaumbuch_Merkmale“, denn IFC erlaubt je Name nur einen.</param>
    public static IEnumerable<IfcSatz> Raum(Projektdaten d, Raum r, Func<string, bool>? vergeben = null)
    {
        foreach (var s in Von(d, r, "Raum")) yield return s;
        if (SollIst.Vergleichen(r, d.Projekt) is { Count: > 0 } soll) yield return new("RaumSoll", Vorsatz + "Soll", [.. soll.Select(z => new IfcMerkmal(z.Feld, Beschreibung(z.Titel, z.Angaben.Einheit), z.Soll is string ? z.SollText(d.Werte) : z.Soll))]);
        if (Raumeinheiten.Von(d.Projekt, r) is { } e) yield return new("RaumEinheit", Vorsatz + "Raumeinheit", [new(nameof(e.Kurz), Texte.Feld(typeof(Raumeinheit), nameof(e.Kurz)), e.Kurz), new(nameof(e.Name), Texte.Feld(typeof(Raumeinheit), nameof(e.Name)), e.Name), new(nameof(e.Art), Texte.Feld(typeof(Raumeinheit), nameof(e.Art)), Texte.Wert(e.Art))]);
        var eigene = from f in Eigenmerkmale.Felder(d.Projekt, typeof(Raum)) let w = f.Lesen(r) where w is not null
            let m = f.Merkmal! let frei = m.IfcSatz is { } s && vergeben?.Invoke(s) != true let name = m.IfcName ?? m.Kennung
            group new IfcMerkmal(frei || m.IfcSatz is null ? name : $"{m.IfcSatz}.{name}", Beschreibung(f.Titel(typeof(Raum)), f.Angaben.Einheit), w) by (Name: frei ? m.IfcSatz! : Vorsatz + Eigenmerkmale.Gruppe, Frei: frei) into g
            select new IfcSatz(g.Key.Frei ? "RaumMerkmale|" + g.Key.Name : "RaumMerkmale", g.Key.Name, [.. g], g.Key.Frei ? Herkunft : null);
        foreach (var s in eigene) yield return s;
        var technik = Technik(r).ToList();
        if (technik.Count > 0) yield return new("RaumTechnik", Vorsatz + "Technik", technik);
    }

    /// <summary>Angaben einer Raumeinheit samt Soll und Gesamthöhe. „Nicht gefordert“ ist keine Angabe.</summary>
    public static IEnumerable<IfcSatz> Raumeinheit(Projektdaten d, Raumeinheit e)
    {
        foreach (var s in Von(d, e, "Raumeinheit"))
        {
            var l = s.Merkmale.Where(m => m.Wert is not false).ToList();
            if (s.Art == "RaumeinheitSoll") l.AddRange(Eigenmerkmale.Felder(d.Projekt, typeof(Raumeinheit)).Where(f => f.Lesen(e) is not null).Select(f => new IfcMerkmal(f.Name, Beschreibung(f.Titel(typeof(Raumeinheit)), f.Angaben.Einheit), f.Lesen(e)!)));
            if (s.Art == "RaumeinheitStamm" && Raumeinheiten.Masse(d.Projekt, e).HoeheMm is { } h) l.Add(new("GesamthoeheMm", Beschreibung(Texte.T("B_Gesamthoehe"), "mm"), h));
            if (l.Count > 0) yield return s with { Merkmale = l };
        }
    }

    /// <summary>Soll-Anforderungen eines Raumtyps. „Nicht gefordert“ ist keine Angabe.</summary>
    public static IfcSatz? Raumtyp(Projektdaten d, Raumtyp t)
    {
        var l = Eigenmerkmale.Alle(d.Projekt, typeof(Raumtyp)).Where(f => f.Merkmal is not null ? f.Lesen(t) is not null : f.Gruppe == "Soll" && f.Lesen(t) is not (null or false)).Select(f => new IfcMerkmal(f.Name, Beschreibung(f.Titel(typeof(Raumtyp)), f.Angaben.Einheit), f.Angaben.Katalog is null ? f.Lesen(t)! : d.Werte.Text(f, f.Lesen(t)))).ToList();
        return l.Count > 0 ? new("RaumtypSoll", Vorsatz + "Soll", l) : null;
    }

    /// <summary>Summen der technischen Ausstattung. Sind keine Teile erfasst, fehlt die Angabe.</summary>
    private static IEnumerable<IfcMerkmal> Technik(Raum r)
    {
        static int? Summe<T>(List<T> l, Func<T, int> anzahl) => l.Count == 0 ? null : l.Sum(anzahl);
        if (SollIst.Steckdosen(r) is { } s) yield return new("Steckdosen", Texte.T("B_Steckdosen"), s);
        if (SollIst.Datenanschluesse(r) is { } d) yield return new("Datenanschluesse", Texte.T("Typen_Datenanschluss"), d);
        if (Summe(r.Leuchten, l => l.Anzahl) is { } l) yield return new("Leuchten", Texte.T("Typen_Leuchte"), l);
        if (SollIst.Beleuchtungsstaerke(r) is { } lx) yield return new("Beleuchtungsstaerke", Beschreibung(Texte.Feld(typeof(Leuchte), nameof(Leuchte.Beleuchtungsstaerke)), "lx"), lx);
        if (Summe(r.Brandmelder, b => b.Anzahl) is { } b) yield return new("Brandmelder", Texte.T("Typen_Brandmelder"), b);
        if (r.Waende.Any(w => w.Heizkoerper.Any(h => h.Leistung is not null))) yield return new("Heizleistung", Beschreibung(Texte.T("B_Heizleistung"), "W"), Convert.ToDecimal(Berechnung.Heizleistung(r)));
    }

    private static string Beschreibung(string titel, string? einheit) => einheit is null ? titel : $"{titel} [{einheit}]";
}
