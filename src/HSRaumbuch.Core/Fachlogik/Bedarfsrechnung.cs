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
    /// <summary>Angelegt, aber ohne Fläche: Der Raum steht noch nicht im Entwurf.</summary>
    public int Ungeplant => Raeume.Count(r => r.Flaeche is null);
    public decimal IstFlaeche => Raeume.Sum(r => r.Flaeche ?? 0);
}

public static class Bedarfsrechnung
{
    /// <summary>Bedarf, unter dem ein Raum zählt: der des Gebäudes, sonst der für alle Gebäude.</summary>
    public static Bedarf? BedarfFuer(Projekt p, int? raumtypId, int gebaeudeId) => raumtypId is null ? null
        : p.Bedarfe.FirstOrDefault(b => b.RaumtypId == raumtypId && b.GebaeudeId == gebaeudeId) ?? p.Bedarfe.FirstOrDefault(b => b.RaumtypId == raumtypId && b.GebaeudeId is null);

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
            var hier = raeume.Where(r => r.RaumtypId == t.Id).ToList();
            foreach (var b in bedarfe.OrderBy(b => b.GebaeudeId is null))
                l.Add(new(t, p.Gebaeude.FirstOrDefault(g => g.Id == b.GebaeudeId), b, [.. hier.Where(r => BedarfFuer(p, t.Id, r.GebaeudeId) == b)]));
            if (hier.Where(r => BedarfFuer(p, t.Id, r.GebaeudeId) is null).ToList() is { Count: > 0 } rest) l.Add(new(t, null, null, rest));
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

    /// <summary>Neue Räume mit fortlaufenden Nummern. Istwerte bleiben leer: Das Soll steht am Raumtyp und im Bedarf und ist noch nicht geplant.</summary>
    public static List<Raum> Erzeugen(Raumtyp t, int gebaeudeId, int geschossId, int? bereichId, string praefix, int anzahl, IEnumerable<string> vorhandene)
    {
        var nummern = vorhandene.ToList();
        var l = new List<Raum>();
        for (var i = 0; i < anzahl; i++)
        {
            var nr = Nummern.Naechste(praefix, nummern); nummern.Add(nr);
            l.Add(new()
            {
                GebaeudeId = gebaeudeId, GeschossId = geschossId, BereichId = bereichId, RaumtypId = t.Id, Nummer = nr, Bezeichnung = t.Name, Nutzungsart = t.Nutzungsart, Flaechenart = t.Flaechenart
            });
        }
        return l;
    }
}
