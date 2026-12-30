using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Ausgabe;

public enum Gaebphase { Leistungsbeschreibung = 81, Kostenanschlag = 82, Angebotsaufforderung = 83 }

/// <summary>
/// Schreibt eine Ausschreibung als GAEB DA XML 3.3 oder 3.4. Die Fassungen unterscheiden sich in den hier genutzten Teilen nur
/// in Namensraum und Versionsangabe. Eigene Preise stehen ausschließlich im Kostenanschlag (X82).
/// </summary>
public static class Gaeb
{
    /// <summary>Die erste Fassung ist die Vorgabe.</summary>
    public static readonly string[] Fassungen = ["3.3", "3.4"];

    public static byte[] Schreiben(Projekt p, Ausschreibung a, IReadOnlyList<Leistungsgruppe> gruppen, Gaebphase phase, string fassung, string programmversion)
    {
        if (!Fassungen.Contains(fassung)) throw new ArgumentOutOfRangeException(nameof(fassung));
        if (!Enum.IsDefined(phase)) throw new ArgumentOutOfRangeException(nameof(phase));
        XNamespace x = $"http://www.gaeb.de/GAEB_DA_XML/DA{(int)phase}/{fassung}"; var preise = phase == Gaebphase.Kostenanschlag;
        XElement E(string name, params object?[] inhalt) => new(x + name, inhalt);
        // Texte nur in p/span: Das Schema erlaubt keinen Text direkt in den umgebenden Elementen
        IEnumerable<XElement> Absaetze(string text) => text.ReplaceLineEndings("\n").Split('\n').Select(z => E("p", E("span", Sauber(z))));
        static decimal Betrag(Leistung l) => Math.Round(Math.Round(l.Menge, 3, MidpointRounding.AwayFromZero) * Math.Round(l.Preis, 3, MidpointRounding.AwayFromZero), 2, MidpointRounding.AwayFromZero);
        XElement? Summe(IEnumerable<Leistung> l) => preise ? E("Totals", E("Total", Zahl(l.Sum(Betrag), 2))) : null;
        XElement Stufe(string typ, int laenge) => E("BoQBkdn", E("Type", typ), E("Length", laenge), E("Num", "Yes"));

        var nr = 0; var jetzt = DateTime.Now; var name = p.Nummer is { Length: > 0 } n ? n : p.Name;
        var oz = gruppen.SelectMany(g => g.Positionen).First().Oz.Split('.');
        var titel = gruppen.Select((g, i) => E("BoQCtgy", new XAttribute("ID", $"T{i + 1}"), new XAttribute("RNoPart", g.Positionen[0].Oz.Split('.')[0]),
            E("LblTx", Absaetze(g.Titel)),
            E("BoQBody", E("Itemlist", g.Positionen.Select(l => E("Item", new XAttribute("ID", $"P{++nr}"), new XAttribute("RNoPart", l.Oz.Split('.')[1]),
                E("Qty", Zahl(l.Menge, 3)), E("QU", Leistungsverzeichnis.Kurz(l.Einheit)),
                preise ? E("UP", Zahl(l.Preis, 3)) : null, preise ? E("IT", Zahl(Betrag(l), 2)) : null,
                // Für die Ausführung gilt allein der Langtext; er darf deshalb nie fehlen
                E("Description", E("CompleteText", E("DetailTxt", E("Text", Absaetze(l.Langtext is { Length: > 0 } t ? t : l.Kurztext))), E("OutlineText", E("OutlTxt", E("TextOutlTxt", Absaetze(l.Kurztext)))))))))),
            Summe(g.Positionen)));

        var dok = new XDocument(new XDeclaration("1.0", "utf-8", null), E("GAEB",
            E("GAEBInfo", E("Version", fassung), E("VersDate", fassung == "3.4" ? "2026-09" : "2021-05"), E("Date", Tag(jetzt)), E("Time", jetzt.ToString("HH:mm:ss", CultureInfo.InvariantCulture)), E("ProgSystem", "HS-Raumbuch"), E("ProgName", Sauber($"HS-Raumbuch {programmversion}", 60))),
            E("PrjInfo", E("NamePrj", Sauber(name, 60)), E("LblPrj", Sauber(p.Name, 100)), E("Cur", "EUR")),
            E("Award", E("DP", (int)phase), E("AwardInfo", E("BoQID", a.Kennung), E("Cur", "EUR")), E("OWN", E("AwardNo", a.Kennung)),
                E("BoQ", new XAttribute("ID", "LV1"),
                    E("BoQInfo", E("Name", Sauber(name, 20)), E("LblBoQ", Sauber(a.Name, 60)), E("Date", Tag(a.ZeitUtc.ToLocalTime())), E("OutlCompl", "AllTxt"), Stufe("BoQLevel", oz[0].Length), Stufe("Item", oz[1].Length), Summe(gruppen.SelectMany(g => g.Positionen))),
                    E("BoQBody", titel)))));
        using var s = new MemoryStream();
        using (var w = XmlWriter.Create(s, new() { Encoding = new UTF8Encoding(false), Indent = true })) dok.Save(w);
        return s.ToArray();
    }

    private static string Tag(DateTime t) => t.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static string Zahl(decimal w, int stellen) => Math.Round(w, stellen, MidpointRounding.AwayFromZero).ToString("F" + stellen, CultureInfo.InvariantCulture);

    /// <summary>Entfernt Zeichen, die in XML nicht vorkommen dürfen, und kürzt ohne ein Zeichen zu zerteilen.</summary>
    private static string Sauber(string t, int hoechstens = int.MaxValue)
    {
        var b = new StringBuilder();
        foreach (var r in t.EnumerateRunes()) // einzelne Ersatzzeichen werden dabei zu U+FFFD
        {
            var z = r.Value is 9 or 10 or 13 ? " " : r.Value < 32 || r.Value is 0xFFFE or 0xFFFF ? "" : r.ToString();
            if (b.Length + z.Length > hoechstens) break;
            b.Append(z);
        }
        return b.ToString();
    }
}
