using System.Collections.Concurrent;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Markdig;
using Markdig.Renderers.Html;
using Markdig.Syntax;

namespace HubeSoft.Raumbuch.Web;

/// <summary>
/// Bedienhandbuch aus Handbuch/&lt;sprache&gt;.md. {{Schluessel}} setzt den Text der Oberfläche ein, damit Beschriftungen im Handbuch und im
/// Programm immer übereinstimmen; Bilder heißen ![Beschreibung](bild:name) und liegen unter wwwroot/handbuch/&lt;sprache&gt;/.
/// </summary>
public static partial class Handbuch
{
    private static readonly MarkdownPipeline Regeln = new MarkdownPipelineBuilder().UsePipeTables().UseGenericAttributes().Build();
    private static readonly ConcurrentDictionary<string, string> Fertig = new();

    /// <summary>Ganze Seite. Online verweist sie auf die Dateien des Programms, als Datei enthält sie Stil und Skript selbst.</summary>
    public static string Seite(string sprache, string bilder = "/handbuch/", bool alsDatei = false) => Fertig.GetOrAdd($"{sprache}|{bilder}|{alsDatei}", _ => Erzeugen(sprache, bilder, alsDatei));

    public static string Quelle(string sprache) => Lesen($"{sprache}.md");

    private static string Lesen(string name)
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream($"Handbuch.{name}") ?? throw new FileNotFoundException(name);
        using var r = new StreamReader(s); return r.ReadToEnd();
    }

    private static string Erzeugen(string sprache, string bilder, bool alsDatei)
    {
        string T(string k) => Texte.In(k, sprache);
        var text = Platzhalter().Replace(Quelle(sprache), m => T(m.Groups[1].Value).TrimEnd('…', ' ')).Replace("(bild:", $"({bilder}{sprache}/");
        text = Bilddatei().Replace(text, "$1.png)");
        var doc = Markdown.Parse(text, Regeln);
        var inhalt = new StringBuilder(); var offen = false;
        foreach (var h in doc.Descendants<HeadingBlock>().Where(h => h.Level is 2 or 3))
        {
            var id = h.GetAttributes().Id ?? throw new InvalidDataException($"{sprache}: Überschrift ohne Kennung in Zeile {h.Line + 1}");
            var titel = WebUtility.HtmlEncode(string.Concat(h.Inline!.Descendants().Select(i => i switch { Markdig.Syntax.Inlines.LiteralInline l => l.Content.ToString(), Markdig.Syntax.Inlines.HtmlEntityInline e => e.Transcoded.ToString(), _ => "" })));
            if (h.Level == 2) { inhalt.Append(offen ? "</ul></li>" : "").Append($"<li><a href=\"#{id}\">{titel}</a><ul>"); offen = true; } else inhalt.Append($"<li><a href=\"#{id}\">{titel}</a></li>");
        }
        if (offen) inhalt.Append("</ul></li>");
        var html = doc.ToHtml(Regeln).Replace("<img ", "<img loading=\"lazy\" width=\"1280\" height=\"800\" ").Replace("<table>", "<div class=\"hs-tabelle-rahmen\"><table class=\"hs-tabelle\">").Replace("</table>", "</table></div>");
        var kopf = alsDatei
            ? $"<script>{Lesen("hs-design.js")}</script><style>{Lesen("hs-design.css")}{Lesen("handbuch.css")}</style>"
            : "<script src=\"/design/hs-design.js\"></script><link rel=\"stylesheet\" href=\"/design/hs-design.css\" /><link rel=\"stylesheet\" href=\"/handbuch/handbuch.css\" /><link rel=\"icon\" type=\"image/svg+xml\" href=\"/symbol.svg\" />";
        var sprachen = string.Concat(new[] { ("de", "Deutsch"), ("en", "English"), ("es", "Español"), ("fr", "Français") }.Select(x => $"<a lang=\"{x.Item1}\" href=\"{(alsDatei ? $"Manual.{x.Item1}.html" : $"/handbuch?sprache={x.Item1}")}\"{(x.Item1 == sprache ? " aria-current=\"true\"" : "")}>{x.Item2}</a>"));
        var version = Assembly.GetExecutingAssembly().GetName().Version!.ToString(3);
        return $"""
            <!DOCTYPE html>
            <html lang="{sprache}">
            <head><meta charset="utf-8" /><meta name="viewport" content="width=device-width, initial-scale=1" /><title>{T("U_Handbuch")} – HS-Raumbuch</title>{kopf}</head>
            <body class="handbuch">
            <a class="hs-sprung" href="#inhalt">{T("U_ZumInhalt")}</a>
            <header class="hs-kopf"><div><span class="titel">HS-Raumbuch</span><div class="untertitel">{T("U_Handbuch")} · {version}</div></div><nav class="rechts" aria-label="{T("U_Sprache")}">{sprachen}</nav></header>
            <div class="buch">
            <nav class="hs-karte verzeichnis" aria-label="{T("U_Inhalt")}"><details open><summary>{T("U_Inhalt")}</summary><ul>{inhalt}</ul></details></nav>
            <main class="hs-karte" id="inhalt" tabindex="-1">{html}</main>
            </div>
            </body>
            </html>
            """;
    }

    [GeneratedRegex(@"\{\{(\w+)\}\}")] private static partial Regex Platzhalter();
    [GeneratedRegex(@"(!\[[^\]]*\]\([^)]+)\)")] private static partial Regex Bilddatei();
}
