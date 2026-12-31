using Microsoft.Playwright;

namespace HubeSoft.Raumbuch.Tests;

/// <summary>Ruft alle Seiten auf und prüft auf fehlende Texte, Überlauf und Skriptfehler. Mit HSRB_BILDER=Ordner entstehen Bildschirmfotos.</summary>
[Collection("Server")]
public sealed class BildTests(Server server)
{
    private static readonly string? Ordner = Environment.GetEnvironmentVariable("HSRB_BILDER");
    public static readonly string[] Seiten = ["/", "/projekt/1", "/projekt/1/gebaeude/1", "/projekt/1/geschoss/2", "/projekt/1/raumeinheit/1", "/projekt/1/raum/2?reiter=uebersicht", "/projekt/1/raum/2?reiter=3d", "/projekt/1/raum/2?reiter=architektur", "/projekt/1/raum/2?reiter=waende", "/projekt/1/raum/2?reiter=fenster", "/projekt/1/raum/2?reiter=tueren",
        "/projekt/1/raum/2?reiter=hls", "/projekt/1/raum/2?reiter=elt", "/projekt/1/raum/2?reiter=schutz", "/projekt/1/raum/2?reiter=ausstattung", "/projekt/1/raum/2?reiter=merkmale", "/projekt/1/raum/2?reiter=verlauf", "/projekt/1/raum/2?reiter=abnahme", "/projekt/1/raum/3?reiter=abnahme", "/projekt/1/modell", "/projekt/1/baustelle", "/projekt/1/baustelle?reiter=maengel", "/projekt/1/baustelle?reiter=termine", "/projekt/1/entwicklung", "/projekt/1/entwicklung?reiter=aenderungen", "/projekt/1/bedarf", "/projekt/1/wartung", "/projekt/1/kosten", "/projekt/1/kosten?reiter=fehlend", "/projekt/1/kosten?reiter=preise", "/projekt/1/kosten?reiter=rahmen", "/projekt/1/kosten?reiter=ausschreibung", "/preise", "/projekt/1/listen", "/projekt/1/listen/Tuer", "/projekt/1/ausgabe", "/projekt/1/import", "/projekt/1/import?reiter=liste", "/projekt/1/import?reiter=dxf", "/projekt/1/import?reiter=ifc", "/kataloge", "/benutzer", "/hilfe", "/handbuch"];

    [Fact]
    public async Task AlleSeiten_OhneFehlendeTexteUndUeberlauf()
    {
        await server.Browser();
        var fehler = await Task.WhenAll(
            Pruefen("de", ColorScheme.Light, 1440), Pruefen("en", ColorScheme.Dark, 1440), Pruefen("de", ColorScheme.Dark, 1440, ForcedColors.Active),
            Pruefen("es", ColorScheme.Light, 720), // entspricht 200 % Zoom bei 1440
            Pruefen("fr", ColorScheme.Dark, 390));
        Assert.Empty(fehler.SelectMany(f => f).Distinct());
    }

    private async Task<List<string>> Pruefen(string sprache, ColorScheme farben, int breite, ForcedColors kontrast = ForcedColors.None)
    {
        var s = await server.Anmelden(sprache, farben: farben, breite: breite, kontrast: kontrast);
        var fehler = new List<string>();
        s.PageError += (_, e) => fehler.Add(e); s.Console += (_, m) => { if (m.Type == "error") fehler.Add($"{s.Url}: {m.Text}"); };
        foreach (var seite in Seiten)
        {
            await s.GotoAsync(server.Adresse + seite);
            await s.WaitForSelectorAsync(seite == "/hilfe" || !seite.Contains("/raum/") ? "main h1" : "[role=tabpanel]");
            await s.WaitForTimeoutAsync(250);
            var text = await s.InnerTextAsync("body");
            var hilfe = sprache switch { "de" => "Hilfe", "en" => "Help", "es" => "Ayuda", _ => "Aide" };
            if (seite != "/handbuch" && await s.InnerTextAsync(".hs-menue a:last-child") != hilfe) fehler.Add($"{seite}: falsche Sprache in der Navigation");
            if (sprache != "de" && System.Text.RegularExpressions.Regex.IsMatch(text, @"\b(Speichern|Löschen|Raum suchen|Fachlisten|Bearbeiten|Abmelden)\b")) fehler.Add($"{seite}: deutscher Text");
            if (sprache != "fr" && System.Text.RegularExpressions.Regex.IsMatch(text, @"\b(Enregistrer|Rechercher un local|Se déconnecter)\b")) fehler.Add($"{seite}: französischer Text");
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(text, @"\b(F|U|A|B|G|K|H|E|Typ|Typen|Pruef)_\w+")) fehler.Add($"{seite}: Schlüssel {m.Value}");
            var zuBreit = await s.EvaluateAsync<int>("document.documentElement.scrollWidth - document.documentElement.clientWidth");
            if (zuBreit > 1) fehler.Add($"{seite}: {zuBreit}px zu breit");
            var ohneName = await s.EvaluateAsync<string[]>("[...document.querySelectorAll('input,select,textarea')].filter(e => !e.labels?.length && !e.getAttribute('aria-label') && e.type != 'hidden').map(e => e.outerHTML.slice(0,120))");
            fehler.AddRange(ohneName.Select(o => $"{seite}: Feld ohne Beschriftung {o}"));
            if (Ordner is not null) await s.ScreenshotAsync(new() { Path = Path.Combine(Ordner, $"{sprache}{breite}{(kontrast == ForcedColors.Active ? "k" : "")}{seite.Replace('/', '_').Replace("?reiter=", "-")}.png") });
        }
        await s.Context.CloseAsync();
        return [.. fehler.Select(f => $"{sprache}{breite} {f}")];
    }
}
