namespace HubeSoft.Raumbuch.Fachlogik;

/// <summary>Fertige Auswertung für Bildschirm, Excel und PDF. Zahlen bleiben Zahlen.</summary>
public sealed record Auswertung(string Titel, IReadOnlyList<string> Spalten, List<object?[]> Zeilen);

/// <summary>Mengen für Ausschreibung: Flächen je Aufbau, Sockelleisten, Türgruppen, Leuchten, Auslässe, DIN-277-Flächen.</summary>
public static class Massenauszug
{
    public static List<Auswertung> Von(Projektdaten d)
    {
        string T(string s) => Texte.T(s);
        var l = new List<Auswertung>();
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
