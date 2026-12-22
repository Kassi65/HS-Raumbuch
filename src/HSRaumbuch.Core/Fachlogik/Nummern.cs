namespace HubeSoft.Raumbuch.Fachlogik;

public static class Nummern
{
    /// <summary>
    /// Nächste freie Nummer „Präfix.n“. Verglichen wird numerisch: Nach 9 folgt 10, nach 10 folgt 11
    /// (die Textsortierung des Altprogramms blieb bei 9 stehen).
    /// </summary>
    public static string Naechste(string praefix, IEnumerable<string> vorhandene)
    {
        var hoechste = 0;
        foreach (var n in vorhandene)
            if (n.StartsWith(praefix + ".", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(n.AsSpan(praefix.Length + 1), System.Globalization.NumberStyles.None, null, out var z) && z < int.MaxValue)
                hoechste = Math.Max(hoechste, z);
        return $"{praefix}.{hoechste + 1}";
    }

    /// <summary>Sortiert Ziffernfolgen als Zahlen: 0.51.9 vor 0.51.10.</summary>
    public static readonly IComparer<string?> Natuerlich = Comparer<string?>.Create(Vergleiche);

    private static int Vergleiche(string? a, string? b)
    {
        a ??= ""; b ??= "";
        int i = 0, j = 0;
        while (i < a.Length && j < b.Length)
        {
            if (char.IsAsciiDigit(a[i]) && char.IsAsciiDigit(b[j]))
            {
                int si = i, sj = j;
                while (i < a.Length && char.IsAsciiDigit(a[i])) i++;
                while (j < b.Length && char.IsAsciiDigit(b[j])) j++;
                var za = a.AsSpan(si, i - si).TrimStart('0'); var zb = b.AsSpan(sj, j - sj).TrimStart('0');
                var c = za.Length != zb.Length ? za.Length.CompareTo(zb.Length) : za.SequenceCompareTo(zb);
                if (c != 0) return c;
            }
            else
            {
                var c = char.ToUpperInvariant(a[i++]).CompareTo(char.ToUpperInvariant(b[j++]));
                if (c != 0) return c;
            }
        }
        var rest = (a.Length - i).CompareTo(b.Length - j);
        return rest != 0 ? rest : string.CompareOrdinal(a, b);
    }
}
