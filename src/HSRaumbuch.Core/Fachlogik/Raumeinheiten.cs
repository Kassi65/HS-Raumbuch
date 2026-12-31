using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Fachlogik;

/// <summary>Berechnete Angaben einer Raumeinheit. Räume, Geschosse und fehlende Geschosse stehen von unten nach oben.</summary>
/// <param name="HoeheMm">Von der untersten Höhenlage bis zur Oberkante des obersten Raums. null = ein nötiges Maß fehlt.</param>
/// <param name="Flaeche">Summe der bekannten Flächen, null = keine bekannt.</param>
/// <param name="OhneFlaeche">Räume, deren Fläche in der Summe fehlt.</param>
public sealed record Einheitsmasse(IReadOnlyList<Raum> Raeume, IReadOnlyList<Geschoss> Geschosse, IReadOnlyList<Geschoss> Fehlend, int? HoeheMm, decimal? Flaeche, int OhneFlaeche)
{
    public string VonBis => Geschosse.Count switch { 0 => "", 1 => Geschosse[0].Kurz, _ => $"{Geschosse[0].Kurz} – {Geschosse[^1].Kurz}" };
}

/// <summary>Geschossübergreifende Raumeinheiten: Zuordnung, Maße und Vorschlag für die Räume je Geschoss.</summary>
public static class Raumeinheiten
{
    public static Raumeinheit? Von(Projekt p, Raum r) => r.RaumeinheitId is not { } id ? null
        : p.Gebaeude.FirstOrDefault(g => g.Id == r.GebaeudeId)?.Raumeinheiten.FirstOrDefault(e => e.Id == id) ?? (r.Raumeinheit?.Id == id ? r.Raumeinheit : null);

    public static Einheitsmasse Masse(Projekt p, Raumeinheit e)
    {
        var g = p.Gebaeude.FirstOrDefault(g => g.Id == e.GebaeudeId); if (g is null) return new([], [], [], null, null, 0);
        var alle = g.Geschosse.OrderBy(x => x.HoehenlageMm).ThenBy(x => x.Kurz, Nummern.Natuerlich).ToList();
        var folge = alle.Select((x, i) => (x.Id, i)).ToDictionary(x => x.Id, x => x.i);
        var raeume = g.Raeume.Where(r => r.RaumeinheitId == e.Id && folge.ContainsKey(r.GeschossId)).OrderBy(r => folge[r.GeschossId]).ThenBy(r => r.Nummer, Nummern.Natuerlich).ToList();
        if (raeume.Count == 0) return new([], [], [], null, null, 0);
        var da = raeume.Select(r => r.GeschossId).ToHashSet(); var (von, bis) = (folge[raeume[0].GeschossId], folge[raeume[^1].GeschossId]);
        var geschosse = alle.Where(x => da.Contains(x.Id)).ToList();
        return new(raeume, geschosse, [.. alle.Skip(von).Take(bis - von + 1).Where(x => !da.Contains(x.Id))], Hoehe(raeume, geschosse), raeume.Any(r => r.Flaeche is not null) ? raeume.Sum(r => r.Flaeche ?? 0) : null, raeume.Count(r => r.Flaeche is null));
    }

    private static int? Hoehe(List<Raum> raeume, List<Geschoss> geschosse)
    {
        // Gleiche Höhenlagen heißen, dass sie nicht gepflegt sind
        if (geschosse.Select(g => g.HoehenlageMm).Distinct().Count() < geschosse.Count) return null;
        var lage = geschosse.ToDictionary(g => g.Id, g => g.HoehenlageMm); var oben = geschosse[^1].Id;
        if (raeume.Any(r => r.GeschossId == oben && r.HoeheMm is null)) return null;
        // Ein hoher Raum weiter unten kann über den obersten hinausragen, z. B. in einem Atrium
        return raeume.Where(r => r.HoeheMm is not null).Max(r => lage[r.GeschossId] + r.HoeheMm!.Value) - geschosse[0].HoehenlageMm;
    }

    /// <summary>Vorschlag für die Raumnummer eines Geschosses, z. B. „TH-01-EG“.</summary>
    public static string Nummer(Raumeinheit e, Geschoss g) => $"{e.Kurz}-{g.Kurz}";

    /// <summary>Neue Räume, je Geschoss einer. Istwerte bleiben leer, bis sie geplant sind.</summary>
    public static List<Raum> Erzeugen(Raumeinheit e, IEnumerable<(Geschoss Geschoss, string Nummer)> geschosse) => [.. geschosse.Select(x => new Raum
    {
        GebaeudeId = e.GebaeudeId, GeschossId = x.Geschoss.Id, RaumeinheitId = e.Id, Nummer = x.Nummer.Trim(), Bezeichnung = e.Name,
        Nutzungsart = e.Art == Raumeinheitsart.Treppenhaus ? "Treppe" : null, Flaechenart = e.Art is Raumeinheitsart.Treppenhaus or Raumeinheitsart.Aufzugsschacht ? Flaechenart.VF : null
    })];
}
