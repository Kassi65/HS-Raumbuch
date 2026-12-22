using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Fachlogik;

public sealed record Leistung(string Oz, string Kurztext, string? Langtext, decimal Menge, Einheit Einheit);
public sealed record Leistungsgruppe(string Gewerk, string Titel, IReadOnlyList<Leistung> Positionen);

/// <summary>Mengenliste je Gewerk als Grundlage für ein Leistungsverzeichnis: Positionen und Mengen, ohne die eigenen Preise.</summary>
public static class Leistungsverzeichnis
{
    /// <summary>Gewerk einer Position, wenn am Preis keines angegeben ist. null = keine sinnvolle Vorgabe.</summary>
    public static string? Gewerk(Preisart art, string? schluessel) => art switch
    {
        Preisart.Wand => schluessel?.StartsWith("WA T", StringComparison.OrdinalIgnoreCase) == true ? Baustelle.Trockenbau : schluessel?.StartsWith("WA M", StringComparison.OrdinalIgnoreCase) == true ? Baustelle.Mauerwerk : null,
        Preisart.Boden or Preisart.Sockel => Baustelle.Bodenbelag, Preisart.Decke => Baustelle.Decken, Preisart.Fenster or Preisart.Sonnenschutz => Baustelle.Fensterbau, Preisart.Tuer => Baustelle.Tueren,
        Preisart.Heizkoerper => Baustelle.Heizung, Preisart.ZuluftAuslass or Preisart.AbluftAuslass => Baustelle.Lueftung,
        Preisart.Sanitaerobjekt or Preisart.Medienanschluss or Preisart.Entwaesserung or Preisart.Entnahmestelle => Baustelle.Sanitaer,
        Preisart.Leuchte or Preisart.Elektroanschluss => Baustelle.Elektro, Preisart.Datenanschluss => Baustelle.It, Preisart.Brandmelder => Baustelle.Brandmeldetechnik, Preisart.Ausstattung => Baustelle.Ausstattung,
        _ => null
    };

    public static List<Leistungsgruppe> Von(Kostenberechnung b, Werte w)
    {
        var folge = w.Auswahl("Gewerk").Select(k => k.Schluessel).ToList();
        int Rang(string g) => folge.IndexOf(g) is >= 0 and var i ? i : int.MaxValue;
        return [.. b.Zeilen.GroupBy(z => z.Gewerk ?? "").OrderBy(g => g.Key.Length == 0).ThenBy(g => Rang(g.Key)).ThenBy(g => g.Key, StringComparer.Ordinal).Select((g, i) =>
            new Leistungsgruppe(g.Key, g.Key.Length == 0 ? Texte.T("A_OhneZuordnung") : w.KatalogText("Gewerk", g.Key),
                [.. g.GroupBy(z => z.Position).OrderBy(p => p.Key.Kostengruppe, StringComparer.Ordinal).ThenBy(p => p.Key.Schluessel, Nummern.Natuerlich).ThenBy(p => p.Key.Bezeichnung, Nummern.Natuerlich)
                    .Select((p, j) => new Leistung($"{i + 1:00}.{(j + 1) * 10:0000}", p.Key.Bezeichnung, p.Key.Langtext, Math.Round(p.Sum(z => z.Menge), 3, MidpointRounding.AwayFromZero), p.Key.Einheit))]))];
    }
}
