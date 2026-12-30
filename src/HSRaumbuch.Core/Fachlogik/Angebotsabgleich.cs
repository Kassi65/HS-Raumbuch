using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Fachlogik;

/// <summary>Position eines Angebots. Preis null = nicht angeboten. Menge und Einheit fehlen in GAEB-Angeboten meist.</summary>
public sealed record Angebotsposition(string Oz, decimal? Preis, decimal? Menge = null, string? Einheit = null, decimal? NachlassProzent = null);

/// <summary>Kennungen = Vergabeschlüssel, die der Bieter zurückgegeben hat. Nachlass = es gibt Nachlässe oder Skonto oberhalb der Positionen.</summary>
public sealed record Angebot(string Bieter, DateOnly? Datum, IReadOnlyList<string> Kennungen, bool Nachlass, IReadOnlyList<Angebotsposition> Positionen);

public enum Angebotsart { Uebernehmbar, Unveraendert, NichtAngeboten, Abweichend, Widerspruch, PreisGeloescht, Unbekannt }

public sealed record Angebotszeile(string Oz, string Bezeichnung, Angebotsart Art, decimal? Preis, decimal? NachlassProzent, Preisposition? Ziel);

/// <summary>Ordnet ein Angebot über die Ordnungszahlen der eingefrorenen Ausschreibung den heutigen Preisen des Projekts zu.</summary>
public static class Angebotsabgleich
{
    /// <summary>null = das Angebot nennt keinen Schlüssel; false = es gehört zu einer anderen Ausschreibung.</summary>
    public static bool? Gehoert(Angebot a, string kennung) => a.Kennungen.Count == 0 ? null : a.Kennungen.Any(k => k.Replace("-", "").Trim('{', '}', ' ').Equals(kennung, StringComparison.OrdinalIgnoreCase));

    public static List<Angebotszeile> Vergleichen(IEnumerable<Leistungsgruppe> ausschreibung, Angebot angebot, IEnumerable<Preisposition> preise)
    {
        var leistungen = ausschreibung.SelectMany(g => g.Positionen).ToList();
        var geboten = angebot.Positionen.ToLookup(p => p.Oz); var ziele = preise.ToDictionary(p => p.Id);
        // Eine Preisposition kann in mehreren Gewerken stehen, hat im Projekt aber nur einen Preis
        var uneins = leistungen.SelectMany(l => geboten[l.Oz].Where(p => p.Preis is not null).Select(p => (l.PreisId, p.Preis))).Distinct().GroupBy(x => x.PreisId).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();
        var zeilen = leistungen.Select(l =>
        {
            var treffer = geboten[l.Oz].ToList(); var p = treffer.FirstOrDefault(); var ziel = ziele.GetValueOrDefault(l.PreisId);
            var art = p?.Preis is null ? Angebotsart.NichtAngeboten
                : ziel is null ? Angebotsart.PreisGeloescht
                : treffer.Count > 1 || uneins.Contains(l.PreisId) ? Angebotsart.Widerspruch
                // Auch die Einheit im Projekt kann sich seit der Ausschreibung geändert haben; der Preis würde dann nicht mehr passen
                : ziel.Einheit != l.Einheit || p.Menge is { } m && m != l.Menge || p.Einheit is { Length: > 0 } e && Leistungsverzeichnis.LiesEinheit(e) != l.Einheit ? Angebotsart.Abweichend
                : ziel.Einheitspreis == p.Preis ? Angebotsart.Unveraendert : Angebotsart.Uebernehmbar;
            return new Angebotszeile(l.Oz, l.Kurztext, art, p?.Preis, p?.NachlassProzent, ziel);
        }).ToList();
        var bekannt = leistungen.Select(l => l.Oz).ToHashSet();
        zeilen.AddRange(angebot.Positionen.Where(p => !bekannt.Contains(p.Oz)).Select(p => new Angebotszeile(p.Oz, "", Angebotsart.Unbekannt, p.Preis, p.NachlassProzent, null)));
        return zeilen;
    }

    /// <summary>Speicherbare Preise. Geändert werden nur Einheitspreis und Preisstand; die Version schützt vor zwischenzeitlichen Änderungen.</summary>
    public static List<Datensatz> Uebernehmen(IEnumerable<Angebotszeile> auswahl, DateOnly preisstand) =>
        [.. auswahl.Where(z => z is { Art: Angebotsart.Uebernehmbar, Ziel: not null }).DistinctBy(z => z.Ziel!.Id).Select(z =>
        {
            var n = new Preisposition { ProjektId = z.Ziel!.ProjektId, Id = z.Ziel.Id, Version = z.Ziel.Version };
            foreach (var f in Feld.Von<Preisposition>()) f.Schreiben(n, f.Lesen(z.Ziel));
            (n.Einheitspreis, n.Preisstand) = (z.Preis!.Value, preisstand);
            return (Datensatz)n;
        })];
}
