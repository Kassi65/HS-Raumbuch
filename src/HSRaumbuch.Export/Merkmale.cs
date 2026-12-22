using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Ausgabe;

public sealed record Merkmal(Raum Raum, string Abschnitt, string Element, string Name, object? Wert, string? Einheit, string? Katalog, int Nachkomma);

/// <summary>Zerlegt Räume in Abschnitt, Element, Merkmal und Wert. Grundlage der Merkmalliste und der Raumblätter.</summary>
public static class Merkmale
{
    public static IEnumerable<Merkmal> Von(Projektdaten d)
    {
        foreach (var r in d.Raeume)
        {
            foreach (var m in Felder(r, r, Texte.Art(typeof(Raum)))) yield return m;
            foreach (var s in Liste.Von(nameof(Raum)).Spalten.Where(s => s.Berechnet))
                if (s.Lesen(new(r, r, null), d) is { } w && w is not "") yield return new(r, Texte.T("A_Berechnet"), Texte.Art(typeof(Raum)), s.Titel, w, s.Einheit, null, s.Nachkomma);
            foreach (var (satz, name) in Teile(r))
                foreach (var m in Felder(r, satz, name)) yield return m;
        }
    }

    /// <summary>Alle Bauteile eines Raums mit lesbarem Namen.</summary>
    public static IEnumerable<(Datensatz Satz, string Name)> Teile(Raum r)
    {
        foreach (var w in r.Waende)
        {
            var wand = $"{Texte.Art(typeof(Wand))} {w.Nummer}";
            yield return (w, wand);
            foreach (var f in w.Fenster) yield return (f, $"{Texte.Art(typeof(Fenster))} {f.Nummer}");
            foreach (var s in w.Tuerseiten) { if (s.Tuer is { } t) yield return (t, $"{Texte.Art(typeof(Tuer))} {t.Nummer}"); yield return (s, $"{Texte.Art(typeof(Tuer))} {s.Tuer?.Nummer} · {wand}"); }
            foreach (var h in w.Heizkoerper) yield return (h, $"{Texte.Art(typeof(Heizkoerper))} · {wand}");
            foreach (var h in w.Sanitaerobjekte) yield return (h, $"{Texte.Art(typeof(Sanitaerobjekt))} · {wand}");
            foreach (var h in w.Medienanschluesse) yield return (h, $"{Texte.Art(typeof(Medienanschluss))} · {wand}");
        }
        foreach (var l in new IEnumerable<Datensatz>[] { r.Leuchten, r.Elektroanschluesse, r.Datenanschluesse, r.Brandmelder, r.Entwaesserungen, r.Entnahmestellen })
            foreach (var x in l) yield return (x, Texte.Art(x.GetType()));
        foreach (var a in r.Ausstattungen) yield return (a, a.Bezeichnung);
    }

    private static IEnumerable<Merkmal> Felder(Raum r, Datensatz satz, string element) =>
        from f in Feld.Von(satz.GetType()) let w = f.Lesen(satz) where w is not null and not ""
        select new Merkmal(r, satz is Raum ? Texte.Gruppe(f.Gruppe) : Texte.Mehrzahl(satz.GetType()), element, Texte.Feld(satz.GetType(), f.Name), w, f.Angaben.Einheit, f.Angaben.Katalog, f.Angaben.Nachkomma);
}

public sealed record Massentabelle(string Titel, IReadOnlyList<string> Spalten, List<object?[]> Zeilen);

/// <summary>Mengen für Ausschreibung: Flächen je Aufbau, Sockelleisten, Türgruppen, Leuchten, Auslässe, DIN-277-Flächen.</summary>
public static class Massenauszug
{
    public static List<Massentabelle> Von(Projektdaten d)
    {
        string T(string s) => Texte.T(s);
        var l = new List<Massentabelle>();
        string Aufbau(string art, string? s) => s is null ? "–" : $"{s} – {d.Werte.KatalogText(art, s)}";

        var din = d.Raeume.GroupBy(r => (G: r.Gebaeude?.Kurz, E: r.Geschoss?.Kurz, H: r.Geschoss?.HoehenlageMm ?? 0, F: r.Flaechenart))
            .OrderBy(g => g.Key.G, Nummern.Natuerlich).ThenBy(g => g.Key.H).ThenBy(g => g.Key.F)
            .Select(g => new object?[] { g.Key.G, g.Key.E, g.Key.F is { } f ? Texte.Wert(f) : "–", g.Count(), g.Sum(r => r.Flaeche ?? 0), g.Sum(r => Berechnung.Volumen(r) ?? 0) }).ToList();
        l.Add(new(T("A_Geschossflaechen"), [T("Typ_Gebaeude"), T("Typ_Geschoss"), T("F_Flaechenart"), T("Typen_Raum"), T("F_Flaeche") + " [m²]", T("B_Volumen") + " [m³]"], din));

        var flaechen = new List<object?[]>();
        flaechen.AddRange(d.Raeume.Where(r => r.Flaeche > 0).GroupBy(r => r.Bodenaufbau).OrderBy(g => g.Key).Select(g => new object?[] { T("F_Bodenaufbau"), Aufbau("Bodenaufbau", g.Key), g.Sum(r => r.Flaeche ?? 0) }));
        flaechen.AddRange(d.Raeume.Where(r => r.Flaeche > 0).GroupBy(r => r.Deckenaufbau).OrderBy(g => g.Key).Select(g => new object?[] { T("F_Deckenaufbau"), Aufbau("Deckenaufbau", g.Key), g.Sum(r => r.Flaeche ?? 0) }));
        flaechen.AddRange(d.Raeume.SelectMany(r => r.Waende).GroupBy(w => w.Aufbau).OrderBy(g => g.Key).Select(g => new object?[] { T("F_Aufbau"), Aufbau("Wandaufbau", g.Key), g.Sum(w => Berechnung.WandflaecheNetto(w, d.Abzug) ?? 0) }));
        l.Add(new(T("A_JeAufbau"), [T("F_Art"), T("F_Beschreibung"), T("A_Summe") + " [m²]"], flaechen));

        var sockel = d.Raeume.Select(r => new object?[] { r.Nummer, r.Bezeichnung, Berechnung.UmfangBrutto(r), Berechnung.UmfangNetto(r, d.Abzug) }).ToList();
        if (sockel.Count > 0) sockel.Add([T("A_Summe"), null, sockel.Sum(z => (decimal)z[2]!), sockel.Sum(z => (decimal)z[3]!)]);
        l.Add(new(T("B_UmfangNetto"), [T("F_Raum_Nummer"), T("Typ_Raum"), T("B_UmfangBrutto") + " [m]", T("B_UmfangNetto") + " [m]"], sockel));

        l.Add(new(T("A_Tuergruppen"), [T("F_Tuertyp"), T("F_BreiteMm") + " [mm]", T("F_HoeheMm") + " [mm]", T("F_Brandschutz"), T("F_Anzahl")],
            [.. d.Tueren.GroupBy(t => (t.Tuertyp, t.BreiteMm, t.HoeheMm, t.Brandschutz)).OrderBy(g => g.Key.Tuertyp).ThenBy(g => g.Key.BreiteMm)
                .Select(g => new object?[] { g.Key.Tuertyp is { } t ? d.Werte.KatalogText("Tuertyp", t) : "–", g.Key.BreiteMm, g.Key.HoeheMm, g.Key.Brandschutz is { } b ? d.Werte.KatalogText("TuerBrandschutz", b) : "–", g.Count() })]));

        l.Add(new(T("Typen_Leuchte"), [T("F_Art"), T("F_Montage"), T("F_Anzahl"), T("B_Beleuchtungsleistung") + " [W]"],
            [.. d.Raeume.SelectMany(r => r.Leuchten).GroupBy(x => (x.Art, x.Montage)).OrderBy(g => g.Key.Art)
                .Select(g => new object?[] { d.Werte.KatalogText("Leuchtentyp", g.Key.Art), g.Key.Montage is { } m ? d.Werte.KatalogText("Montage", m) : "–", g.Sum(x => x.Anzahl), g.Sum(Berechnung.Beleuchtungsleistung) })]));

        var aus = d.Raeume.Where(r => r.ZuluftAuslassAnzahl > 0).GroupBy(r => (r.ZuluftAuslass, r.ZuluftAuslassLaengeMm, r.ZuluftAuslassBreiteMm, r.ZuluftAuslassDurchmesserMm))
                .Select(g => new object?[] { T("F_ZuluftAuslass"), g.Key.ZuluftAuslass, g.Key.ZuluftAuslassLaengeMm, g.Key.ZuluftAuslassBreiteMm, g.Key.ZuluftAuslassDurchmesserMm, g.Sum(r => r.ZuluftAuslassAnzahl) })
            .Concat(d.Raeume.Where(r => r.AbluftAuslassAnzahl > 0).GroupBy(r => (r.AbluftAuslass, r.AbluftAuslassLaengeMm, r.AbluftAuslassBreiteMm, r.AbluftAuslassDurchmesserMm))
                .Select(g => new object?[] { T("F_AbluftAuslass"), g.Key.AbluftAuslass, g.Key.AbluftAuslassLaengeMm, g.Key.AbluftAuslassBreiteMm, g.Key.AbluftAuslassDurchmesserMm, g.Sum(r => r.AbluftAuslassAnzahl) })).ToList();
        l.Add(new(T("A_Auslaesse"), [T("F_Art"), T("F_Bezeichnung"), T("F_LaengeMm") + " [mm]", T("F_BreiteMm") + " [mm]", T("F_DurchmesserMm") + " [mm]", T("F_Anzahl")], aus));
        return l;
    }
}
