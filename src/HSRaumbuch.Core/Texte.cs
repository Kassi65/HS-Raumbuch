using System.Globalization;
using System.Resources;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch;

/// <summary>Texte der Kernbibliothek in der Sprache des laufenden Vorgangs (CurrentUICulture). Rückfall ist Englisch.</summary>
public static class Texte
{
    private static readonly ResourceManager Quelle = new("HubeSoft.Raumbuch.Texte", typeof(Texte).Assembly);
    public static readonly string[] Sprachen = ["de", "en", "es", "fr"];

    public static string T(string schluessel) => Quelle.GetString(schluessel) ?? schluessel;
    public static string F(string schluessel, params object?[] werte) => string.Format(CultureInfo.CurrentCulture, T(schluessel), werte);
    public static string In(string schluessel, string sprache) => Quelle.GetString(schluessel, new CultureInfo(sprache)) ?? schluessel;
    public static string Sprache => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;

    /// <summary>Eigene Merkmale haben keinen Text im Programm; ohne ihre Festlegung bleibt nur die Kennung.</summary>
    public static string Feld(Type typ, string name) => name.StartsWith(Fachlogik.Eigenmerkmale.Vorsatz, StringComparison.Ordinal) ? name[Fachlogik.Eigenmerkmale.Vorsatz.Length..] : Quelle.GetString($"F_{typ.Name}_{name}") ?? T("F_" + name);
    public static string Gruppe(string name) => T("G_" + name);
    public static string Art(Type typ) => T("Typ_" + typ.Name);
    public static string Mehrzahl(Type typ) => T("Typen_" + typ.Name);
    public static string Wert(Enum e) => T($"E_{e.GetType().Name}_{e}");
}

/// <summary>Wandelt Feldwerte in Text und zurück, in der Sprache des Vorgangs. Auswahlwerte über den Katalog.</summary>
public sealed class Werte(IEnumerable<Katalogeintrag> katalog)
{
    /// <summary>Nur so viele Nachkommastellen, wie der Wert hat, höchstens drei.</summary>
    public const int NachBedarf = -1;
    private readonly Dictionary<(string, string), Katalogeintrag> _katalog = katalog.ToDictionary(k => (k.Art, k.Schluessel));
    private readonly ILookup<string, Katalogeintrag> _jeArt = katalog.OrderBy(k => k.Sortierung).ThenBy(k => k.TextDe).ToLookup(k => k.Art);

    /// <summary>Auswählbare Werte. Ein stillgelegter Wert bleibt wählbar, solange er am Satz gesetzt ist.</summary>
    public IEnumerable<Katalogeintrag> Auswahl(string art, string? gesetzt = null) => _jeArt[art].Where(k => k.Aktiv || k.Schluessel == gesetzt);
    public string KatalogText(string art, string schluessel) => _katalog.TryGetValue((art, schluessel), out var k) ? k.Text(Texte.Sprache) : schluessel;

    /// <summary>Fachbereich, der zu einem Gewerk Stand und Mängel melden darf; unbekannt = nur Bauleitung und Verwaltung.</summary>
    public Fachbereich Fach(string gewerk) => _katalog.GetValueOrDefault(("Gewerk", gewerk))?.Fach ?? Fachbereich.Keiner;
    public IEnumerable<Katalogeintrag> Pruefpunkte(string gewerk) => _jeArt["Pruefpunkt"].Where(k => k.Aktiv && k.Gewerk == gewerk);

    public string Text(Feld f, object? wert) => Text(wert, f.Angaben.Katalog, f.Angaben.Nachkomma);

    public string Text(object? wert, string? katalogArt = null, int nachkomma = 2) => wert switch
    {
        null => "",
        string s => katalogArt is null ? s : KatalogText(katalogArt, s),
        bool b => Texte.T(b ? "A_Ja" : "A_Nein"),
        Enum e => Texte.Wert(e),
        int i => i.ToString("N0", CultureInfo.CurrentCulture),
        decimal d => d.ToString(nachkomma == NachBedarf ? "#,##0.###" : "N" + nachkomma, CultureInfo.CurrentCulture),
        DateOnly t => t.ToString("d", CultureInfo.CurrentCulture),
        _ => Convert.ToString(wert, CultureInfo.CurrentCulture) ?? ""
    };

    /// <summary>
    /// Liest eine Eingabe. Zahlen in der Schreibweise der Sprache; eindeutige Dezimalpunkte werden auch
    /// bei deutscher Schreibweise verstanden („2.5“), Tausendertrennungen nur in korrekten Dreiergruppen.
    /// </summary>
    public static bool Lesen(Type typ, string? text, out object? wert)
    {
        wert = null; text = text?.Trim();
        if (string.IsNullOrEmpty(text)) return true;
        var k = CultureInfo.CurrentCulture;
        if (typ == typeof(string)) { wert = text; return true; }
        if (typ == typeof(DateOnly)) { if (!DateOnly.TryParse(text, k, out var d) && !DateOnly.TryParseExact(text, "yyyy-MM-dd", out d)) return false; wert = d; return true; }
        if (typ == typeof(int) || typ == typeof(decimal))
        {
            if (!Zahl(text, k.NumberFormat, out var z)) return false;
            if (typ == typeof(decimal)) { wert = z; return true; }
            if (z != Math.Truncate(z) || z is < int.MinValue or > int.MaxValue) return false;
            wert = (int)z; return true;
        }
        return false;
    }

    private static bool Zahl(string text, NumberFormatInfo n, out decimal z)
    {
        var t = text.Replace("\u00a0", "").Replace("\u202f", "").Replace(" ", "").Replace('−', '-');
        var gruppe = n.NumberGroupSeparator.Trim('\u00a0', '\u202f', ' ');
        z = 0;
        if (gruppe.Length > 0 && t.Contains(gruppe, StringComparison.Ordinal))
        {
            var ganz = t.Split(n.NumberDecimalSeparator)[0].TrimStart('-', '+').Split(gruppe);
            if (ganz[0].Length is >= 1 and <= 3 && ganz.Skip(1).All(g => g.Length == 3)) t = t.Replace(gruppe, "");
            else if (gruppe is "." or "," && t.Split(gruppe).Length == 2 && !t.Contains(n.NumberDecimalSeparator, StringComparison.Ordinal)) t = t.Replace(gruppe, n.NumberDecimalSeparator);
            else return false;
        }
        else if (n.NumberDecimalSeparator == "," && t.Contains('.')) t = t.Replace('.', ',');
        return decimal.TryParse(t, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, n, out z);
    }
}
