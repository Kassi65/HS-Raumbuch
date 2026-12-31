using System.Globalization;
using System.Text;

namespace HubeSoft.Raumbuch.Ausgabe;

/// <summary>
/// Zerlegt eine STEP-Datei (ISO 10303-21) in ihre Anweisungen, ohne sie zu deuten. Aneinandergereiht ergeben die Stücke wieder genau die Datei.
/// Nötig, weil xbim beim Speichern Zahlen rundet, unbekannte Bauteile weglässt und den Dateikopf neu schreibt.
/// </summary>
internal static class StepText
{
    /// <summary>Jedes Stück reicht bis einschließlich Semikolon, führende Leerzeichen und Kommentare gehören dazu. Es gilt nur bis zum nächsten Schritt.</summary>
    public static IEnumerable<ReadOnlyMemory<byte>> Anweisungen(Stream s)
    {
        var p = new byte[1 << 17]; int anfang = 0, i = 0, ende = 0; var (text, kommentar) = (false, false); byte vorher = 0;
        while (true)
        {
            for (; i < ende; i++)
            {
                var z = p[i];
                if (kommentar) { if (z == '/' && vorher == '*') { kommentar = false; z = 0; } }
                else if (z == '\'') text = !text; // ein doppeltes Hochkomma schaltet zweimal um
                else if (text) { }
                else if (z == '*' && vorher == '/') { kommentar = true; z = 0; }
                else if (z == ';') { yield return p.AsMemory(anfang, i + 1 - anfang); anfang = i + 1; }
                vorher = z;
            }
            if (anfang > 0) { Array.Copy(p, anfang, p, 0, ende - anfang); (ende, i, anfang) = (ende - anfang, i - anfang, 0); }
            if (ende == p.Length) Array.Resize(ref p, checked(p.Length * 2));
            var n = s.Read(p, ende, p.Length - ende);
            if (n == 0) { if (ende > 0) yield return p.AsMemory(0, ende); yield break; }
            ende += n;
        }
    }

    /// <summary>Nummer (0 bei Anweisungen ohne) und Schlüsselwort. <paramref name="ab"/> ist die Stelle dahinter.</summary>
    public static (long Nummer, string Wort) Kopf(ReadOnlySpan<byte> a, out int ab)
    {
        var i = Leer(a, 0); long nr = 0;
        if (i < a.Length && a[i] == '#') { nr = Zahl(a, ref i); i = Leer(a, i); if (i < a.Length && a[i] == '=') i = Leer(a, i + 1); }
        var von = i; while (i < a.Length && (char.IsAsciiLetterOrDigit((char)a[i]) || a[i] is (byte)'_' or (byte)'-')) i++;
        ab = i; return (nr, Encoding.ASCII.GetString(a[von..i]).ToUpperInvariant());
    }

    /// <summary>Angaben der obersten Klammer als Rohtext.</summary>
    public static List<string> Angaben(ReadOnlySpan<byte> a, int ab)
    {
        var l = new List<string>(); int tiefe = 0, von = 0; var text = false;
        for (var i = Leer(a, ab); i < a.Length; i++)
        {
            var z = (char)a[i];
            if (z == '\'') text = !text;
            if (text) continue;
            if (z == '/' && i + 1 < a.Length && a[i + 1] == '*') { i = Leer(a, i) - 1; continue; }
            if (z == '(' && tiefe++ == 0) von = i + 1;
            var schluss = z == ')' && --tiefe == 0;
            if (schluss || z == ',' && tiefe == 1) { l.Add(Encoding.Latin1.GetString(a[von..i]).Trim()); von = i + 1; }
            if (schluss) break;
        }
        return l;
    }

    /// <summary>Alle Verweise „#n“ außerhalb von Texten und Kommentaren.</summary>
    public static void Verweise(ReadOnlySpan<byte> a, int ab, List<long> l)
    {
        l.Clear(); var text = false;
        for (var i = ab; i < a.Length;)
        {
            if (a[i] == '\'') { text = !text; i++; }
            else if (text) i++;
            else if (a[i] == '#') l.Add(Zahl(a, ref i));
            else if (a[i] == '/' && i + 1 < a.Length && a[i + 1] == '*') i = Leer(a, i);
            else i++;
        }
    }
    public static List<long> Verweise(string rohtext) { var l = new List<long>(); Verweise(Encoding.Latin1.GetBytes(rohtext), 0, l); return l; }

    /// <summary>Text mit Hochkommas, wie er in der Datei steht. Alles außerhalb von druckbarem ASCII wird verschlüsselt.</summary>
    public static string Schreiben(string text)
    {
        var b = new StringBuilder("'"); var art = 0; // 0 lesbar, 4 oder 8 Stellen je Zeichen
        foreach (var z in text.EnumerateRunes())
        {
            var neu = z.Value is >= ' ' and <= '~' ? 0 : z.IsBmp ? 4 : 8;
            if (neu != art) { if (art != 0) b.Append(@"\X0\"); if (neu != 0) b.Append(neu == 4 ? @"\X2\" : @"\X4\"); art = neu; }
            if (neu != 0) b.Append(z.Value.ToString("X" + neu, CultureInfo.InvariantCulture)); else b.Append((char)z.Value, z.Value is '\'' or '\\' ? 2 : 1);
        }
        return b.Append(art != 0 ? @"\X0\'" : "'").ToString();
    }

    /// <summary>Gegenstück zu <see cref="Schreiben"/>; versteht auch die älteren Schreibweisen \X\ und \S\. Null bei „$“.</summary>
    public static string? Lesen(string roh)
    {
        if (roh.Length < 2 || roh[0] != '\'') return null;
        var t = roh[1..^1].Replace("''", "'"); var b = new StringBuilder();
        for (var i = 0; i < t.Length;)
        {
            var r = t.AsSpan(i); int ende;
            if (r.StartsWith(@"\\")) { b.Append('\\'); i += 2; }
            else if (r.StartsWith(@"\S\") && r.Length > 3) { b.Append((char)(r[3] + 128)); i += 4; }
            else if (r.StartsWith(@"\X\") && r.Length > 4 && int.TryParse(r.Slice(3, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var c)) { b.Append((char)c); i += 5; }
            else if ((r.StartsWith(@"\X2\") || r.StartsWith(@"\X4\")) && (ende = r.IndexOf(@"\X0\")) > 0)
            {
                var n = r[2] == '2' ? 4 : 8;
                for (var k = 4; k + n <= ende; k += n)
                    if (int.TryParse(r.Slice(k, n), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var w)) { if (n == 4) b.Append((char)w); else if (Rune.IsValid(w)) b.Append(new Rune(w)); }
                i += ende + 4;
            }
            else { b.Append(t[i]); i++; }
        }
        return b.ToString();
    }

    private static long Zahl(ReadOnlySpan<byte> a, ref int i) { long n = 0; for (i++; i < a.Length && a[i] is >= (byte)'0' and <= (byte)'9'; i++) n = checked(n * 10 + a[i] - '0'); return n; }

    /// <summary>Nächste Stelle nach Leerzeichen und Kommentaren.</summary>
    private static int Leer(ReadOnlySpan<byte> a, int i)
    {
        while (i < a.Length)
            if (a[i] <= ' ') i++;
            else if (a[i] == '/' && i + 1 < a.Length && a[i + 1] == '*') { var e = a[(i + 2)..].IndexOf("*/"u8); i = e < 0 ? a.Length : i + 2 + e + 2; }
            else break;
        return i;
    }
}
