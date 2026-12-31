using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Fachlogik;

public static class Kennzeichnung
{
    /// <summary>Alle Gebäude, Geschosse, Bereiche, Raumeinheiten, Räume und Bauteile, die ein Referenzkennzeichen tragen können.</summary>
    public static IEnumerable<IGekennzeichnet> Alle(Projektdaten d)
    {
        foreach (var g in d.Projekt.Gebaeude) { yield return g; foreach (var x in g.Geschosse) yield return x; foreach (var x in g.Bereiche) yield return x; foreach (var x in g.Raumeinheiten) { yield return x; foreach (var a in x.Ausstattungen) yield return a; } }
        foreach (var t in d.Tueren) yield return t;
        foreach (var r in d.Raeume)
        {
            yield return r;
            foreach (var w in r.Waende) { yield return w; foreach (var x in w.Fenster.Concat<IGekennzeichnet>(w.Heizkoerper).Concat(w.Sanitaerobjekte).Concat(w.Medienanschluesse)) yield return x; }
            foreach (var x in r.Leuchten.Concat<IGekennzeichnet>(r.Elektroanschluesse).Concat(r.Datenanschluesse).Concat(r.Brandmelder).Concat(r.Entwaesserungen).Concat(r.Entnahmestellen).Concat(r.Ausstattungen)) yield return x;
        }
    }
}
