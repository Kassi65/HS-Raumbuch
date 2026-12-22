using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Fachlogik;

/// <summary>Soll und Ist eines Raumtyps. Ohne Bedarf ist das Soll 0, ohne Raumtyp stehen hier Räume ohne Zuordnung.</summary>
public sealed record Bedarfszeile(Raumtyp? Typ, Gebaeude? Gebaeude, Bedarf? Bedarf, IReadOnlyList<Raum> Raeume)
{
    public int SollAnzahl => Bedarf?.Anzahl ?? 0;
    public int IstAnzahl => Raeume.Count;
    public int Fehlend => Math.Max(0, SollAnzahl - IstAnzahl);
    /// <summary>Sollfläche je Raum: aus dem Bedarf, sonst die Mindestfläche des Raumtyps.</summary>
    public decimal? JeRaum => Bedarf?.SollFlaeche ?? Typ?.MinFlaeche;
    /// <summary>null = Sollfläche nicht angegeben.</summary>
    public decimal? SollFlaeche => SollAnzahl == 0 ? 0 : SollAnzahl * JeRaum;
    public decimal IstFlaeche => Raeume.Sum(r => r.Flaeche ?? 0);
}

public static class Bedarfsrechnung
{
    /// <summary>
    /// Ein Bedarf ohne Gebäude gilt für alle Gebäude, die für diesen Raumtyp keinen eigenen Bedarf haben.
    /// So wird jeder Raum genau einmal gezählt.
    /// </summary>
    public static List<Bedarfszeile> Von(Projekt p)
    {
        var raeume = p.Gebaeude.SelectMany(g => g.Raeume).ToList();
        var l = new List<Bedarfszeile>();
        foreach (var t in p.Raumtypen)
        {
            var bedarfe = p.Bedarfe.Where(b => b.RaumtypId == t.Id).ToList();
            var eigene = bedarfe.Where(b => b.GebaeudeId is not null).Select(b => b.GebaeudeId!.Value).ToHashSet();
            var hier = raeume.Where(r => r.RaumtypId == t.Id).ToList();
            foreach (var b in bedarfe.OrderBy(b => b.GebaeudeId is null))
                l.Add(new(t, p.Gebaeude.FirstOrDefault(g => g.Id == b.GebaeudeId), b, [.. hier.Where(r => b.GebaeudeId is { } g ? r.GebaeudeId == g : !eigene.Contains(r.GebaeudeId))]));
            if (bedarfe.All(b => b.GebaeudeId is not null) && hier.Where(r => !eigene.Contains(r.GebaeudeId)).ToList() is { Count: > 0 } rest) l.Add(new(t, null, null, rest));
        }
        if (raeume.Where(r => r.RaumtypId is null).ToList() is { Count: > 0 } ohne) l.Add(new(null, null, null, ohne));
        return l;
    }

    /// <summary>Summen je Flächenart: Soll nach der Angabe am Raumtyp, Ist nach der Angabe am Raum.</summary>
    public static List<(Flaechenart? Art, int SollAnzahl, int IstAnzahl, decimal SollFlaeche, decimal IstFlaeche)> JeFlaechenart(IReadOnlyList<Bedarfszeile> zeilen)
    {
        var raeume = zeilen.SelectMany(z => z.Raeume).ToList();
        return [.. zeilen.Where(z => z.SollAnzahl > 0).Select(z => z.Typ?.Flaechenart).Concat(raeume.Select(r => r.Flaechenart)).Distinct().OrderBy(a => a is null).ThenBy(a => a).Select(a =>
            (a, zeilen.Where(z => z.Typ?.Flaechenart == a).Sum(z => z.SollAnzahl), raeume.Count(r => r.Flaechenart == a),
             zeilen.Where(z => z.Typ?.Flaechenart == a).Sum(z => z.SollFlaeche ?? 0), raeume.Where(r => r.Flaechenart == a).Sum(r => r.Flaeche ?? 0)))];
    }

    public static List<Auswertung> Auswertungen(Projekt p)
    {
        string T(string s) => Texte.T(s);
        var z = Von(p); var je = JeFlaechenart(z);
        string[] zahlen = [$"{T("A_Soll")} {T("Typen_Raum")}", $"{T("A_Ist")} {T("Typen_Raum")}", T("A_Differenz"), $"{T("A_Soll")} [m²]", $"{T("A_Ist")} [m²]", $"{T("A_Differenz")} [m²]"];
        return
        [
            new(T("U_SollIst"), [T("Typ_Raumtyp"), T("Typ_Gebaeude"), .. zahlen],
                [.. z.Select(x => new object?[] { x.Typ?.Name ?? T("A_OhneRaumtyp"), x.Gebaeude?.Kurz, x.SollAnzahl, x.IstAnzahl, x.IstAnzahl - x.SollAnzahl, x.SollFlaeche, x.IstFlaeche, x.IstFlaeche - x.SollFlaeche })]),
            new(T("A_JeFlaechenart"), [T("F_Flaechenart"), .. zahlen],
                [.. je.Select(x => Zeile(x.Art is { } a ? Texte.Wert(a) : "–", x.SollAnzahl, x.IstAnzahl, x.SollFlaeche, x.IstFlaeche)),
                 Zeile(T("A_Summe"), je.Sum(x => x.SollAnzahl), je.Sum(x => x.IstAnzahl), je.Sum(x => x.SollFlaeche), je.Sum(x => x.IstFlaeche))])
        ];
        static object?[] Zeile(string name, int soll, int ist, decimal sollFlaeche, decimal istFlaeche) => [name, soll, ist, ist - soll, sollFlaeche, istFlaeche, istFlaeche - sollFlaeche];
    }

    /// <summary>Neue Räume mit fortlaufenden Nummern und den Sollwerten des Raumtyps als Startwerten.</summary>
    public static List<Raum> Erzeugen(Raumtyp t, decimal? flaeche, int gebaeudeId, int geschossId, int? bereichId, string praefix, int anzahl, IEnumerable<string> vorhandene)
    {
        var nummern = vorhandene.ToList();
        var l = new List<Raum>();
        for (var i = 0; i < anzahl; i++)
        {
            var nr = Nummern.Naechste(praefix, nummern); nummern.Add(nr);
            l.Add(new()
            {
                GebaeudeId = gebaeudeId, GeschossId = geschossId, BereichId = bereichId, RaumtypId = t.Id, Nummer = nr, Bezeichnung = t.Name, Nutzungsart = t.Nutzungsart, Flaechenart = t.Flaechenart,
                Flaeche = flaeche, HoeheMm = t.MinHoeheMm, TempWinter = t.MinTempWinter, TempSommer = t.MaxTempSommer, Luftwechsel = t.MinLuftwechsel, Schalldaemmung = t.MinSchalldaemmung, Barrierefrei = t.MussBarrierefrei
            });
        }
        return l;
    }
}
