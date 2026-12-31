using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Text.Unicode;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Fachlogik;

/// <summary>
/// Eigene Merkmale eines Projekts. Jedes erscheint als <see cref="Feld"/> „M_Kennung“ und läuft damit durch dieselben Formulare, Listen, Importe und Ausgaben wie die festen Felder.
/// Am Raum steht der Istwert, an Raumeinheit und Raumtyp das Soll. Gespeichert wird beides als JSON mit sortierten Kennungen; Werte sind string, decimal oder bool.
/// </summary>
public static partial class Eigenmerkmale
{
    public const string Vorsatz = "M_", Gruppe = "Merkmale";
    public const int Textlaenge = 255; public const decimal Groesster = 1_000_000_000m;
    /// <summary>Vorsätze, unter denen buildingSMART oder das Programm selbst Eigenschaftssätze festlegt.</summary>
    public static readonly string[] VergebeneSaetze = ["Pset_", "Qto_", "HSRaumbuch_"];
    private static readonly JsonSerializerOptions Form = new() { Encoder = JavaScriptEncoder.Create(UnicodeRanges.All) };

    // ---------- Felder ----------

    /// <summary>Aktive Merkmale als Felder: am Raum alle, an Raumeinheit und Raumtyp die mit Vergleich, sonst keine.</summary>
    public static IReadOnlyList<Feld> Felder(Projekt? p, Type typ) => typ != typeof(Raum) && !Soll(typ) || p is null ? [] :
        [.. Geordnet(p.Merkmale).Where(m => m.Aktiv && (typ == typeof(Raum) || m.Vergleich != Merkmalvergleich.Keiner)).Select(m => new Feld(m, Soll(typ)))];

    private static bool Soll(Type typ) => typ == typeof(Raumtyp) || typ == typeof(Raumeinheit);

    /// <summary>Feste Felder und eigene Merkmale.</summary>
    public static IEnumerable<Feld> Alle(Projekt? p, Type typ) => Feld.Von(typ).Concat(Felder(p, typ));

    /// <summary>Auch stillgelegte, für den Verlauf.</summary>
    public static Feld? Finden(IEnumerable<Merkmaldefinition> l, Type? typ, string? feld) => feld is null || typ is null ? null
        : !feld.StartsWith(Vorsatz, StringComparison.Ordinal) ? Feld.Von(typ).FirstOrDefault(f => f.Name == feld)
        : l.FirstOrDefault(m => Vorsatz + m.Kennung == feld) is { } d ? new Feld(d, Soll(typ)) : null;

    /// <summary>Titel eines Felds aus Verlauf oder Vergleich; ist die Festlegung gelöscht, bleibt die Kennung.</summary>
    public static string Titel(IEnumerable<Merkmaldefinition> l, Type typ, string feld) => Finden(l, typ, feld) is { Merkmal: not null } f ? f.Titel(typ) : Texte.Feld(typ, feld);

    public static IEnumerable<Merkmaldefinition> Geordnet(IEnumerable<Merkmaldefinition> l) => l.OrderBy(m => m.Reihenfolge ?? int.MaxValue).ThenBy(m => m.Name, Nummern.Natuerlich);

    // ---------- Werte ----------

    public static SortedDictionary<string, object> Werte(string? json)
    {
        var l = new SortedDictionary<string, object>(StringComparer.Ordinal);
        if (string.IsNullOrEmpty(json)) return l;
        using var d = JsonDocument.Parse(json);
        foreach (var x in d.RootElement.EnumerateObject())
            if (x.Value.ValueKind switch { JsonValueKind.String => x.Value.GetString(), JsonValueKind.Number => x.Value.GetDecimal(), JsonValueKind.True => true, JsonValueKind.False => false, _ => (object?)null } is { } w) l[x.Name] = w;
        return l;
    }

    /// <summary>Gleiche Werte ergeben immer denselben Text, sonst meldete der Versionsvergleich Unterschiede, die keine sind.</summary>
    public static string? AlsJson(SortedDictionary<string, object> werte)
    {
        if (werte.Count == 0) return null;
        using var s = new MemoryStream();
        using (var w = new Utf8JsonWriter(s, new() { Encoder = Form.Encoder }))
        {
            w.WriteStartObject();
            foreach (var (k, x) in werte)
                if (x is bool b) w.WriteBoolean(k, b);
                else if (x is decimal z) { w.WritePropertyName(k); w.WriteRawValue(Math.Round(z, 3, MidpointRounding.AwayFromZero).ToString("0.###", CultureInfo.InvariantCulture)); }
                else w.WriteString(k, (string)x);
            w.WriteEndObject();
        }
        return Encoding.UTF8.GetString(s.ToArray());
    }

    public static object? Lesen(object satz, string kennung) => satz is IMerkmaltraeger { Zusatzwerte: { } j } && Werte(j).TryGetValue(kennung, out var w) ? w : null;

    public static void Schreiben(object satz, string kennung, object? wert)
    {
        var t = (IMerkmaltraeger)satz; var l = Werte(t.Zusatzwerte);
        if (wert is string s) wert = s.Trim() is { Length: > 0 } x ? x : null;
        if (wert is null) l.Remove(kennung); else l[kennung] = wert;
        t.Zusatzwerte = AlsJson(l);
    }

    /// <summary>Kennungen, deren Werte sich unterscheiden.</summary>
    public static IEnumerable<(string Kennung, object? Alt, object? Neu)> Unterschiede(string? alt, string? neu)
    {
        var (a, b) = (Werte(alt), Werte(neu));
        return a.Keys.Union(b.Keys).Order(StringComparer.Ordinal).Select(k => (k, a.GetValueOrDefault(k), b.GetValueOrDefault(k))).Where(x => !Equals(x.Item2, x.Item3));
    }

    // ---------- Prüfung ----------

    /// <summary>Prüft einen Wert gegen seine Festlegung; null = zulässig.</summary>
    public static Pruefmeldung? Pruefen(Merkmaldefinition m, object? wert) => (m.Art, wert) switch
    {
        (_, null) => null,
        (Merkmalart.Zahl, decimal z) => Math.Abs(z) > Groesster ? new(Vorsatz + m.Kennung, "Pruef_Max", Groesster) : null,
        (Merkmalart.JaNein, bool) => null,
        (Merkmalart.Text, string t) => t.Length > Textlaenge ? new(Vorsatz + m.Kennung, "Pruef_Laenge", Textlaenge) : null,
        (Merkmalart.Auswahl, string t) when m.Auswahl.Contains(t) => null,
        _ => new(Vorsatz + m.Kennung, "Pruef_Ungueltig")
    };

    internal static IEnumerable<Pruefmeldung> Pruefen(Merkmaldefinition m)
    {
        if (string.IsNullOrEmpty(m.Kennung)) yield return new(nameof(m.Kennung), "Pruef_Pflicht");
        else if (!Muster().IsMatch(m.Kennung)) yield return new(nameof(m.Kennung), "Pruef_Kennung");
        if (m.Fach == Fachbereich.Keiner) yield return new(nameof(m.Fach), "Pruef_Ungueltig"); // Räume ändert immer ein Fachbereich
        if (m.Art == Merkmalart.Auswahl && m.Auswahl.Count == 0) yield return new(nameof(m.Auswahlwerte), "Pruef_Pflicht");
        if (m.Auswahl.Any(a => a.Length > Textlaenge)) yield return new(nameof(m.Auswahlwerte), "Pruef_Laenge", Textlaenge);
        if (m.Vergleich is Merkmalvergleich.Mindestens or Merkmalvergleich.Hoechstens && m.Art != Merkmalart.Zahl) yield return new(nameof(m.Vergleich), "Pruef_NurZahl");
        if (VergebeneSaetze.Any(v => m.IfcSatz?.StartsWith(v, StringComparison.OrdinalIgnoreCase) == true)) yield return new(nameof(m.IfcSatz), "Pruef_IfcSatz", string.Join(", ", VergebeneSaetze));
    }

    [GeneratedRegex("^[A-Za-z][A-Za-z0-9_]*$")] private static partial Regex Muster();

    /// <summary>Kennung aus dem Namen, wenn der Nutzer keine angibt: „Fläche je Platz“ wird „FlaecheJePlatz“.</summary>
    public static string Kennung(string name)
    {
        var t = name.Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("Ä", "Ae").Replace("Ö", "Oe").Replace("Ü", "Ue").Replace("ß", "ss").Normalize(NormalizationForm.FormD);
        var b = new StringBuilder(); var gross = true;
        foreach (var c in t)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (!char.IsAsciiLetterOrDigit(c)) { gross = true; continue; }
            if (b.Length == 0 && char.IsAsciiDigit(c)) b.Append('M');
            b.Append(gross ? char.ToUpperInvariant(c) : c); gross = false;
        }
        return b.Length > 40 ? b.ToString(0, 40) : b.ToString();
    }
}
