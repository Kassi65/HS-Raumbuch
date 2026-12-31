using System.IO.Compression;
using System.Text.Json;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Fachlogik;

// Diese Datensätze stehen als JSON in der Datenbank: Eigenschaften nicht umbenennen, neue nur hinten anfügen
public sealed record Standmenge(int RaumId, string Gebaeude, string Geschoss, string Raum, Preisart Art, string? Schluessel, Einheit Einheit, decimal Menge, int RaumeinheitId = 0);
public sealed record Standkosten(int RaumId, string Gebaeude, string Geschoss, string Raum, string Kostengruppe, string? Gewerk, string Position, Einheit Einheit, decimal Menge, decimal Preis, decimal Betrag, int RaumeinheitId = 0);
public sealed record Standdaten(List<Standmenge> Mengen, List<Standkosten> Kosten)
{
    public byte[] Packen() => Packung.Packen(this);
    public static Standdaten Entpacken(byte[] daten) => Packung.Entpacken<Standdaten>(daten) ?? new([], []);
}

/// <summary>Speicherform eingefrorener Daten: JSON, mit Brotli gepackt.</summary>
public static class Packung
{
    public static byte[] Packen<T>(T wert)
    {
        using var ziel = new MemoryStream();
        using (var b = new BrotliStream(ziel, CompressionLevel.Optimal)) JsonSerializer.Serialize(b, wert);
        return ziel.ToArray();
    }
    public static T? Entpacken<T>(byte[] daten)
    {
        using var b = new BrotliStream(new MemoryStream(daten), CompressionMode.Decompress);
        return JsonSerializer.Deserialize<T>(b);
    }
}

public enum Standsicht { Kostengruppe, Gewerk, Gebaeude, Geschoss, Raum, Position }
public enum Entwicklungsart { Neu, Entfallen, Geaendert, Gleich }

public sealed record Unterschied(string Titel, string? Ort, Einheit? Einheit, decimal? Vorher, decimal? Nachher)
{
    public decimal Differenz => (Nachher ?? 0) - (Vorher ?? 0);
    public Entwicklungsart Art => Vorher is null ? Entwicklungsart.Neu : Nachher is null ? Entwicklungsart.Entfallen : Vorher == Nachher ? Entwicklungsart.Gleich : Entwicklungsart.Geaendert;
}

/// <summary>Hält Mengen und Kosten fest und vergleicht zwei Stände.</summary>
public static class Entwicklung
{
    public static Standdaten Erfassen(Projektdaten d, Kostenberechnung b)
    {
        static (int Raum, string Gebaeude, string Geschoss, string Titel, int Einheit) Ort(Mengenposten p) => (p.Raum?.Id ?? 0, p.Gebaeude?.Kurz ?? "", p.Raum?.Geschoss?.Kurz ?? "", p.Raum is { } r ? $"{r.Nummer} {r.Bezeichnung}" : p.Raumeinheit is { } e ? $"{e.Kurz} {e.Name}" : "", p.Raumeinheit?.Id ?? 0);
        // Je Bauteil eine Menge in seiner üblichen Einheit, unabhängig davon, ob es schon einen Preis gibt
        var mengen = Fachlogik.Mengen.Von(d).Select(p => (p, e: Fachlogik.Mengen.Einheiten(p.Art).Cast<Einheit?>().FirstOrDefault(e => p.Menge(e!.Value) is not null))).Where(x => x.e is not null)
            .GroupBy(x => (Ort: Ort(x.p), x.p.Art, x.p.Schluessel, E: x.e!.Value))
            .Select(g => new Standmenge(g.Key.Ort.Raum, g.Key.Ort.Gebaeude, g.Key.Ort.Geschoss, g.Key.Ort.Titel, g.Key.Art, g.Key.Schluessel, g.Key.E, g.Sum(x => x.p.Menge(g.Key.E)!.Value), g.Key.Ort.Einheit)).ToList();
        var kosten = b.Zeilen.GroupBy(z => (Ort: Ort(z.Posten), z.Kostengruppe, z.Gewerk, z.Position.Bezeichnung, z.Position.Einheit, z.Position.Einheitspreis))
            .Select(g => new Standkosten(g.Key.Ort.Raum, g.Key.Ort.Gebaeude, g.Key.Ort.Geschoss, g.Key.Ort.Titel, g.Key.Kostengruppe, g.Key.Gewerk, g.Key.Bezeichnung, g.Key.Einheit, g.Sum(z => z.Menge), g.Key.Einheitspreis, g.Sum(z => z.Betrag), g.Key.Ort.Einheit)).ToList();
        return new(mengen, kosten);
    }

    /// <summary>Einzelkosten zweier Stände, zusammengefasst nach der gewählten Sicht. Räume und Raumeinheiten werden über ihre Kennung zugeordnet, eine neue Raumnummer zählt nicht als neuer Raum.</summary>
    public static List<Unterschied> Kosten(Standdaten a, Standdaten b, Standsicht s, Werte w)
    {
        string K(Standkosten z) => s switch
        {
            Standsicht.Kostengruppe => z.Kostengruppe, Standsicht.Gewerk => z.Gewerk ?? "", Standsicht.Gebaeude => z.Gebaeude, Standsicht.Geschoss => $"{z.Gebaeude} · {z.Geschoss}",
            Standsicht.Raum => z.RaumId > 0 ? z.RaumId.ToString(System.Globalization.CultureInfo.InvariantCulture) : z.RaumeinheitId > 0 ? $"e{z.RaumeinheitId}" : "g" + z.Gebaeude, _ => z.Position
        };
        string Titel(Standkosten z) => s switch
        {
            Standsicht.Kostengruppe => w.KatalogText("Kostengruppe", z.Kostengruppe), Standsicht.Gewerk => z.Gewerk is { } g ? w.KatalogText("Gewerk", g) : Texte.T("A_OhneZuordnung"),
            Standsicht.Raum => z.RaumId > 0 || z.RaumeinheitId > 0 ? z.Raum : Texte.T("A_OhneRaum"), Standsicht.Geschoss when z.RaumId == 0 => $"{z.Gebaeude} · {Texte.T("A_OhneGeschoss")}", _ => K(z)
        };
        var (va, vb) = (a.Kosten.ToLookup(K), b.Kosten.ToLookup(K));
        return [.. va.Select(g => g.Key).Union(vb.Select(g => g.Key)).Select(k => new Unterschied(Titel((vb[k].FirstOrDefault() ?? va[k].First())), s == Standsicht.Raum ? (vb[k].FirstOrDefault() ?? va[k].First()).Gebaeude : null, null,
            va[k].Any() ? va[k].Sum(z => z.Betrag) : null, vb[k].Any() ? vb[k].Sum(z => z.Betrag) : null)).OrderBy(u => u.Ort, Nummern.Natuerlich).ThenBy(u => u.Titel, Nummern.Natuerlich)];
    }

    public static List<Unterschied> Mengen(Standdaten a, Standdaten b, bool jeRaum, Werte w)
    {
        (Preisart, string, Einheit, int, int, string) K(Standmenge m) => (m.Art, (m.Schluessel ?? "").ToUpperInvariant(), m.Einheit, jeRaum ? m.RaumId : 0, jeRaum ? m.RaumeinheitId : 0, jeRaum && m.RaumId == 0 ? m.Gebaeude : "");
        var (va, vb) = (a.Mengen.ToLookup(K), b.Mengen.ToLookup(K));
        return [.. va.Select(g => g.Key).Union(vb.Select(g => g.Key)).Select(k =>
        {
            var z = vb[k].FirstOrDefault() ?? va[k].First();
            return (z.Art, U: new Unterschied(z.Schluessel is null ? Texte.Wert(z.Art) : $"{Texte.Wert(z.Art)}: {Kostenrechnung.Bezeichnung(z.Art, z.Schluessel, w)}", jeRaum ? $"{z.Gebaeude} {z.Raum}".Trim() : null, z.Einheit, va[k].Any() ? va[k].Sum(x => x.Menge) : null, vb[k].Any() ? vb[k].Sum(x => x.Menge) : null));
        }).OrderBy(x => x.U.Ort, Nummern.Natuerlich).ThenBy(x => x.Art).ThenBy(x => x.U.Titel, Nummern.Natuerlich).Select(x => x.U)];
    }

    public static Auswertung Tabelle(string titel, IEnumerable<Unterschied> l, bool ort, string spalte, string vorher, string nachher, bool einheit) => new(titel,
        [.. ort ? [Texte.T("Typ_Raum")] : Array.Empty<string>(), spalte, .. einheit ? [Texte.T("F_Einheit")] : Array.Empty<string>(), vorher, nachher, Texte.T("A_Differenz"), Texte.T("A_Veraenderung")],
        [.. l.Select(u => (object?[])[.. ort ? [u.Ort] : Array.Empty<object?>(), u.Titel, .. einheit ? [u.Einheit is { } e ? Texte.Wert(e) : null] : Array.Empty<object?>(), u.Vorher, u.Nachher, u.Differenz, Texte.Wert(u.Art)])]);
}
