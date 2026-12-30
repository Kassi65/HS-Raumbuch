using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using HubeSoft.Raumbuch.Fachlogik;

namespace HubeSoft.Raumbuch.Ausgabe;

/// <summary>Liest Angebote (X84) in GAEB DA XML 3.3 und 3.4. Gebraucht werden Ordnungszahlen und Einheitspreise.</summary>
public static partial class GaebLesen
{
    public const int HoechstensMb = 20;

    [GeneratedRegex(@"^http://www\.gaeb\.de/GAEB_DA_XML/DA(\d\d)[A-Z]*/(\d\.\d)$")] private static partial Regex Namensraum();

    public static Angebot Lesen(byte[] datei)
    {
        // GAEB 90 (D84) besteht aus reinen Textzeilen, GAEB 2000 (P84) beginnt mit „#“
        var anfang = datei.AsSpan(0, Math.Min(datei.Length, 200)); var ersteZeichen = Encoding.Latin1.GetString(anfang).Replace("\0", "").TrimStart('ï', '»', '¿', 'ÿ', 'þ', ' ', '\r', '\n', '\t');
        if (ersteZeichen.Length > 0 && ersteZeichen[0] != '<') throw new InvalidDataException("I_GaebAlt");
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance); // manche Programme schreiben Windows-1252
        XElement g;
        try
        {
            using var r = XmlReader.Create(new MemoryStream(datei), new() { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = HoechstensMb * 1024L * 1024 });
            g = XDocument.Load(r).Root!;
        }
        catch (XmlException) { throw new InvalidDataException("I_GaebUngueltig"); }

        if (g.Name.LocalName != "GAEB") throw new InvalidDataException("I_GaebUngueltig");
        var art = Namensraum().Match(g.Name.NamespaceName);
        if (!art.Success || !Gaeb.Fassungen.Contains(art.Groups[2].Value)) throw new InvalidDataException("I_GaebFassung");
        if (art.Groups[1].Value != "84") throw new InvalidDataException("I_GaebPhase");

        var x = g.Name.Namespace;
        static string? Text(XElement? e) => e?.Value.Trim() is { Length: > 0 } t ? t : null;
        static decimal? Zahl(XElement? e) => Text(e) is not { } t ? null : decimal.TryParse(t, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var z) && Math.Abs(z) < 1_000_000_000_000 ? z : throw new InvalidDataException("I_GaebUngueltig");
        static DateOnly? Tag(XElement? e) => Text(e) is { Length: >= 10 } t && DateOnly.TryParseExact(t[..10], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
        bool Nachlass(XElement e) => Zahl(e.Element(x + "DiscountPcnt")) is { } p && p != 0 || Zahl(e.Element(x + "DiscountAmt")) is { } b && b != 0 || e.Element(x + "TotalLSUM") is not null;

        var vergabe = g.Element(x + "Award"); var info = vergabe?.Element(x + "AwardInfo"); var bieter = vergabe?.Element(x + "CTR"); var lv = vergabe?.Element(x + "BoQ");
        if (lv is null) throw new InvalidDataException("I_GaebUngueltig");
        if (Text(info?.Element(x + "Cur")) is { } w && !w.Equals("EUR", StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("I_GaebWaehrung");

        var positionen = new List<Angebotsposition>();
        foreach (var i in lv.Descendants(x + "Item"))
        {
            var stufen = i.Ancestors(x + "BoQCtgy").Take(6).ToList();
            if (stufen.Count > 5) throw new InvalidDataException("I_GaebUngueltig"); // mehr lässt GAEB nicht zu
            var teile = stufen.AsEnumerable().Reverse().Append(i).Select(e => ((string?)e.Attribute("RNoPart"))?.Trim());
            positionen.Add(new(string.Join('.', teile) + (((string?)i.Attribute("RNoIndex"))?.Trim() is { Length: > 0 } index ? "." + index : ""),
                Text(i.Element(x + "NotOffered")) == "Yes" ? null : Zahl(i.Element(x + "UP")) is >= 0 and { } preis ? preis : null, Zahl(i.Element(x + "Qty")), Text(i.Element(x + "QU")), Zahl(i.Element(x + "DiscountPcnt")) is { } nachlass && nachlass != 0 ? nachlass : null));
        }
        if (positionen.Count == 0) throw new InvalidDataException("I_GaebUngueltig");
        return new(Text(bieter?.Element(x + "Address")?.Element(x + "Name1")) ?? "", Tag(info?.Element(x + "BidDate")) ?? Tag(g.Element(x + "GAEBInfo")?.Element(x + "Date")),
            [.. new[] { Text(info?.Element(x + "BoQID")), Text(bieter?.Element(x + "AwardNo")) }.OfType<string>()], lv.Descendants(x + "Totals").Any(Nachlass) || info?.Element(x + "CashDiscount") is not null, positionen);
    }
}
