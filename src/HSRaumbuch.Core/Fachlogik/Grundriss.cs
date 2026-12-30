using System.Text.Json;

namespace HubeSoft.Raumbuch.Fachlogik;

/// <summary>Ecke in mm. Bogen gehört zur Kante nach der Ecke (DXF-„bulge“: 0 = gerade, positiv = gegen den Uhrzeigersinn).</summary>
public readonly record struct Ecke(double X, double Y, double Bogen = 0);

/// <summary>Importierter Umriss eines Raums, gespeichert als JSON <c>[[x,y,bogen],…]</c> mit dem Ursprung links unten.</summary>
public static class Grundriss
{
    private const int MaxEcken = 1000;

    public static string? Schreiben(IReadOnlyList<Ecke> ecken)
    {
        if (ecken.Count is < 2 or > MaxEcken) return null;
        var (x, y) = (ecken.Min(e => e.X), ecken.Min(e => e.Y));
        return JsonSerializer.Serialize(ecken.Select(e => new[] { Math.Round(e.X - x), Math.Round(e.Y - y), Math.Round(e.Bogen, 5) }));
    }

    /// <summary>Unlesbare Angaben gelten als nicht vorhanden.</summary>
    public static List<Ecke>? Lesen(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        try
        {
            var l = JsonSerializer.Deserialize<double[][]>(text);
            return l is { Length: >= 2 and <= MaxEcken } && l.All(p => p is { Length: 3 }) ? [.. l.Select(p => new Ecke(p[0], p[1], p[2]))] : null;
        }
        catch (JsonException) { return null; }
    }

    /// <summary>Lage der linken unteren Ecke des Umrisses (kleinstes x und y) und des Fußbodens im Gebäudemodell in mm, als <c>[x,y,z]</c>.</summary>
    public static string LageSchreiben(double x, double y, double z) => JsonSerializer.Serialize(new[] { Math.Round(x, 1) + 0.0, Math.Round(y, 1) + 0.0, Math.Round(z, 1) + 0.0 });
    public static (double X, double Y, double Z)? LageLesen(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        try { return JsonSerializer.Deserialize<double[]>(text) is { Length: 3 } l ? (l[0], l[1], l[2]) : null; }
        catch (JsonException) { return null; }
    }
}
