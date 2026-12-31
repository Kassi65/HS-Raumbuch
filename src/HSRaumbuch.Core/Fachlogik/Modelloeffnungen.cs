using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Fachlogik;

/// <summary>
/// Tür oder Fenster von einem Raum aus gesehen, in Modellkoordinaten (mm, x nach Osten, y nach Norden, z nach oben).
/// Von und Bis liegen auf der Innenseite der Wand; links von dieser Richtung geht es in die Wand hinein.
/// </summary>
/// <param name="Raum">GlobalId des Raums im Modell.</param>
/// <param name="Wand">Linienzug der ganzen Wand, für Öffnungen mit angenommener Lage.</param>
/// <param name="LageAngenommen">Der Abstand in der Wand ist nicht erfasst.</param>
/// <param name="HoeheAngenommen">Die Brüstungshöhe ist nicht erfasst.</param>
public sealed record Oeffnungslage(int RaumId, string Raum, Formpunkt Von, Formpunkt Bis, double Unten, double Hoehe, double Boden, double Wandhoehe, double? Dicke, IReadOnlyList<Formpunkt> Wand, bool LageAngenommen, bool HoeheAngenommen);

/// <summary>Tür oder Fenster des Raumbuchs für den Vergleich mit dem Gebäudemodell. Eine Tür zwischen zwei Räumen kommt nur einmal vor und hat dann zwei Lagen.</summary>
public sealed record Modelloeffnung(string Kennung, string Art, string Name, IReadOnlyList<Oeffnungslage> Lagen);

/// <summary>Türen und Fenster des Raumbuchs an ihrer Stelle im Gebäudemodell. Wird immer berechnet und nie gespeichert.</summary>
public static class Modelloeffnungen
{
    /// <summary>Nur Räume mit importiertem Umriss und bekannter Lage; für andere lässt sich keine Stelle im Modell angeben.</summary>
    public static List<Modelloeffnung> Von(IEnumerable<Raum> raeume, IReadOnlyDictionary<int, string> kennungen)
    {
        var alle = new Dictionary<string, (Formteil Teil, List<Oeffnungslage> Lagen)>();
        foreach (var r in raeume)
        {
            if (Grundriss.LageLesen(r.Lage) is not { } l || Raumform.Von(r) is not { Quelle: Formquelle.Umriss } f) continue;
            foreach (var w in f.Waende)
            {
                var wand = w.Punkte.Select(p => new Formpunkt(p.X + l.X, p.Y + l.Y)).ToList();
                foreach (var t in w.Teile.Where(t => t.Art is "tuer" or "fenster"))
                {
                    var k = (t.Art == "tuer" ? "T" : "F") + t.Id;
                    if (!alle.TryGetValue(k, out var e)) alle[k] = e = (t, []);
                    e.Lagen.Add(new(r.Id, kennungen[r.Id], Stelle(wand, t.Links), Stelle(wand, t.Links + t.Breite), l.Z + t.Unten, t.Hoehe, l.Z, w.Hoehe, r.Waende.FirstOrDefault(x => x.Nummer == w.Nummer)?.DickeMm, wand, t.LageAngenommen, t.HoeheAngenommen));
                }
            }
        }
        return [.. alle.Select(x => new Modelloeffnung(x.Key, x.Value.Teil.Art, x.Value.Teil.Name, x.Value.Lagen))];
    }

    /// <summary>Alle Türen und Fenster in Wänden, auch die ohne bekannte Stelle im Modell. Eine Tür zählt einmal.</summary>
    public static int Anzahl(IEnumerable<Raum> raeume)
    {
        var waende = raeume.SelectMany(r => r.Waende).ToList();
        return waende.Sum(w => w.Fenster.Count) + waende.SelectMany(w => w.Tuerseiten).Select(s => s.TuerId).Distinct().Count();
    }

    /// <summary>Punkt auf dem Linienzug in der angegebenen Entfernung vom Anfang.</summary>
    private static Formpunkt Stelle(List<Formpunkt> p, double weg)
    {
        for (var i = 1; i < p.Count; i++)
        {
            var (dx, dy) = (p[i].X - p[i - 1].X, p[i].Y - p[i - 1].Y); var s = Math.Sqrt(dx * dx + dy * dy);
            if (weg <= s && s > 0) return new(p[i - 1].X + dx * weg / s, p[i - 1].Y + dy * weg / s);
            weg -= s;
        }
        return p[^1];
    }
}
