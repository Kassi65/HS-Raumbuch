using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace HubeSoft.Raumbuch.Tests;

[Collection("Server")]
public sealed class WeitereAblaufTests(Server server)
{
    private static ILocator Knopf(IPage s, string name) => s.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });
    private static async Task Oeffnen(IPage s, string adresse) { await s.GotoAsync(adresse); await s.WaitForSelectorAsync("[role=tabpanel]"); }
    private static async Task Bild(IPage s, string name)
    {
        if (Environment.GetEnvironmentVariable("HSRB_BILDER") is { Length: > 0 } o) await s.ScreenshotAsync(new() { Path = Path.Combine(o, name + ".png") });
    }

    [Fact]
    public async Task Raum_DuplizierenUndWerteUebernehmen()
    {
        var s = await server.Anmelden();
        await Oeffnen(s, server.Adresse + "/projekt/1/raum/9?reiter=architektur");
        await Knopf(s, "Duplizieren").ClickAsync(); await Bild(s, "d-duplizieren");
        await s.Locator("dialog input").First.FillAsync("0.9.99");
        await s.Locator("dialog .haupt").ClickAsync();
        await Expect(s.Locator("h1")).ToContainTextAsync("0.9.99");
        // Werte aus einem anderen Raum: erst Vorschau, dann Übernahme ins Formular, erst danach Speichern
        await s.GetByRole(AriaRole.Button, new() { Name = "Werte übernehmen" }).First.ClickAsync();
        await s.SelectOptionAsync("#kq", "0");
        await Expect(s.Locator("dialog table")).ToBeVisibleAsync(); await Bild(s, "d-kopieren");
        await s.Locator("dialog .haupt").ClickAsync();
        await Expect(s.Locator("dialog")).ToHaveCountAsync(0);
        await Knopf(s, "Speichern").ClickAsync();
        await Expect(s.Locator(".hs-aktionen .meldung")).ToContainTextAsync("Gespeichert");
        await Expect(s.Locator("h1")).ToContainTextAsync("0.9.99"); // die Nummer wird nie mitkopiert
        await Knopf(s, "Löschen").ClickAsync(); await Bild(s, "d-loeschen");
        await Knopf(s, "Endgültig löschen").ClickAsync();
        await Expect(s).ToHaveURLAsync(new Regex("/geschoss/\\d+$"));
        await Expect(s.GetByRole(AriaRole.Link, new() { NameRegex = new("^0\\.9\\.99") })).ToHaveCountAsync(0);
        await s.Context.CloseAsync();
    }

    [Fact]
    public async Task NeueTuer_WirdGleichEinerWandZugeordnet()
    {
        var s = await server.Anmelden();
        await Oeffnen(s, server.Adresse + "/projekt/1/raum/2?reiter=tueren");
        await s.GetByRole(AriaRole.Button, new() { Name = "+ Tür", Exact = true }).ClickAsync();
        await s.Locator("dialog input").First.FillAsync("T-NEU"); await s.Keyboard.PressAsync("Tab"); await Bild(s, "d-tuer");
        await s.Locator("dialog .haupt").ClickAsync();
        await Expect(s.Locator("dialog")).ToContainTextAsync("Wand"); await Bild(s, "d-tuerseite");
        await s.Locator("dialog").GetByLabel("Wand").SelectOptionAsync(new SelectOptionValue { Index = 1 });
        await s.Locator("dialog .haupt").ClickAsync();
        await Expect(s.Locator("dialog")).ToHaveCountAsync(0);
        await Expect(s.Locator("td", new() { HasText = "T-NEU" }).First).ToBeVisibleAsync();
        await s.Context.CloseAsync();
    }

    [Fact]
    public async Task Vdi3805_ImportierenUndHeizkoerperWaehlen()
    {
        const string probe = "010;6;200204;Musterwärme GmbH;20260101;;;\r\n100;1;1;Flachheizkörper;;;;\r\n110;1;1;Modell Eins;;;;\r\n700;1;1;600;100;Typ 22;;M;\r\n710.01;1;400;\r\n710.01;2;1000;\r\n710.02;1;1500.5;1.3;;;;\r\n";
        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
        var s = await server.Anmelden();
        await s.GotoAsync(server.Adresse + "/kataloge");
        await s.SetInputFilesAsync("#vdi", new FilePayload { Name = "probe.vdi", MimeType = "text/plain", Buffer = System.Text.Encoding.GetEncoding(1252).GetBytes(probe) });
        await Expect(s.Locator("main")).ToContainTextAsync("Musterwärme GmbH");
        await Knopf(s, "Übernehmen").ClickAsync();
        await Expect(s.Locator(".meldung", new() { HasText = "2 Datensätze übernommen" })).ToBeVisibleAsync();
        await Oeffnen(s, server.Adresse + "/projekt/1/raum/10?reiter=hls");
        await s.GetByRole(AriaRole.Button, new() { Name = "+ Heizkörper" }).ClickAsync();
        await Knopf(s, "Aus VDI-3805-Daten wählen").ClickAsync();
        var zeile = s.Locator("dialog tr", new() { HasText = "1.501" }).Or(s.Locator("dialog tr", new() { HasText = "1.500" })).Or(s.Locator("dialog tr", new() { HasText = "1000" })).First;
        await Expect(zeile).ToBeVisibleAsync(); await Bild(s, "d-vdi");
        await zeile.GetByRole(AriaRole.Button).ClickAsync();
        await Expect(s.Locator("dialog").Last.GetByLabel("Modell")).ToHaveValueAsync("Modell Eins Typ 22"); await Bild(s, "d-heizkoerper");
        await s.Locator("dialog").GetByLabel("Wand").SelectOptionAsync(new SelectOptionValue { Index = 1 });
        await s.Locator("dialog .haupt").ClickAsync();
        await Expect(s.Locator("dialog")).ToHaveCountAsync(0);
        await Expect(s.Locator("td", new() { HasText = "Modell Eins" }).First).ToBeVisibleAsync();
        await s.Context.CloseAsync();
    }

    [Fact]
    public async Task Ansicht_SpeichernUndLaden()
    {
        var s = await server.Anmelden();
        await s.GotoAsync(server.Adresse + "/projekt/1/listen/Raum");
        await s.GetByLabel("Filter für Raumnummer").Or(s.GetByLabel("Filter für Nummer")).First.FillAsync("0.1.2"); await s.Keyboard.PressAsync("Tab");
        await Expect(s.Locator(".hs-aktionen .meldung")).ToContainTextAsync("1 Eintr");
        await Knopf(s, "Ansicht speichern").ClickAsync(); await s.FillAsync("#an", "Nur Raum 2"); await s.Locator("dialog .haupt").ClickAsync();
        await Expect(s.Locator("dialog")).ToHaveCountAsync(0);
        await s.GotoAsync(server.Adresse + "/projekt/1/listen/Raum");
        await s.SelectOptionAsync("#vorlage", "Nur Raum 2");
        await Expect(s.Locator(".hs-aktionen .meldung")).ToContainTextAsync("1 Eintr");
        await s.Context.CloseAsync();
    }

    [Fact]
    public async Task AlleAusgaben_SindUeberDieSeiteAbrufbar()
    {
        var s = await server.Anmelden("fr");
        var adressen = new HashSet<string>();
        foreach (var seite in new[] { "/projekt/1/ausgabe", "/projekt/1/import", "/projekt/1/listen/Raum", "/projekt/1/raum/3", "/projekt/1/kosten", "/projekt/1/baustelle", "/projekt/1/baustelle?reiter=maengel", "/projekt/1/baustelle?reiter=termine", "/projekt/1/entwicklung", "/projekt/1/entwicklung?reiter=aenderungen", "/projekt/1/raum/3?reiter=abnahme", "/projekt/1/bedarf", "/projekt/1/wartung" })
        {
            await s.GotoAsync(server.Adresse + seite); await s.WaitForSelectorAsync("a[href*='/ausgabe/1/']");
            adressen.UnionWith(await s.EvaluateAsync<string[]>("() => [...document.querySelectorAll(\"a[href*='/ausgabe/1/']\")].map(a => a.href)"));
        }
        Assert.True(adressen.Count >= 10, string.Join("\n", adressen));
        foreach (var a in adressen)
        {
            var r = await s.APIRequest.GetAsync(a); var inhalt = await r.BodyAsync();
            Assert.True(r.Status == 200 && inhalt.Length > 200, $"{a}: {r.Status}, {inhalt.Length} Byte");
            Assert.StartsWith("attachment", r.Headers["content-disposition"]);
        }
        await s.Context.CloseAsync();
    }

    /// <summary>25 offene Seiten, alle ändern gleichzeitig etwas und speichern. Nichts darf verloren gehen.</summary>
    [Fact]
    public async Task Last_25SitzungenSpeichernGleichzeitig()
    {
        var erste = await server.Anmelden(); var stand = await erste.Context.StorageStateAsync(); await erste.Context.CloseAsync();
        var browser = await server.Browser();
        var seiten = await Task.WhenAll(Enumerable.Range(0, 25).Select(async i =>
        {
            var k = await browser.NewContextAsync(new() { IgnoreHTTPSErrors = true, StorageState = stand, Locale = "de" }); k.SetDefaultTimeout(30000);
            var s = await k.NewPageAsync(); await s.GotoAsync(server.Adresse + "/projekt/1/raum/11?reiter=waende"); await s.WaitForSelectorAsync("[role=tabpanel]");
            return s;
        }));
        var uhr = Stopwatch.StartNew();
        await Task.WhenAll(seiten.Select(async (s, i) =>
        {
            await s.GetByRole(AriaRole.Button, new() { Name = "+ Wand" }).ClickAsync();
            await s.Locator("dialog input").First.FillAsync($"L{i:00}"); await s.Keyboard.PressAsync("Tab");
            await s.Locator("dialog .haupt").ClickAsync();
            await Expect(s.Locator("dialog")).ToHaveCountAsync(0, new() { Timeout = 30000 });
        }));
        uhr.Stop();
        var json = await (await seiten[0].APIRequest.GetAsync(server.Adresse + "/ausgabe/1/projekt.json")).TextAsync();
        JsonDocument.Parse(json).Dispose();
        Assert.Equal(25, Regex.Matches(json, "\"L\\d\\d\"").Select(m => m.Value).Distinct().Count());
        Assert.True(uhr.Elapsed < TimeSpan.FromSeconds(20), $"Speichern dauerte {uhr.Elapsed}");
        foreach (var s in seiten) await s.Context.CloseAsync();
    }
}

/// <summary>Bildschirmfotos für die README-Dateien: HSRB_DOKUBILDER=&lt;Ordner docs&gt; setzen.</summary>
[Collection("Server")]
public sealed class Dokubilder(Server server)
{
    [Fact]
    public async Task Aufnehmen()
    {
        if (Environment.GetEnvironmentVariable("HSRB_DOKUBILDER") is not { Length: > 0 } ordner) return;
        foreach (var sprache in new[] { "de", "en", "es", "fr" })
        {
            var hell = await server.Anmelden(sprache, breite: 1280, hoehe: 800);
            await hell.GotoAsync(server.Adresse + "/projekt/1/raum/2?reiter=architektur"); await hell.WaitForSelectorAsync("[role=tabpanel] input");
            await hell.ScreenshotAsync(new() { Path = Path.Combine(ordner, $"screenshot-{sprache}-hell.png") }); await hell.Context.CloseAsync();
            var dunkel = await server.Anmelden(sprache, farben: ColorScheme.Dark, breite: 1280, hoehe: 800);
            await dunkel.GotoAsync(server.Adresse + "/projekt/1/listen/Raum"); await dunkel.WaitForSelectorAsync("tbody a");
            await dunkel.ScreenshotAsync(new() { Path = Path.Combine(ordner, $"screenshot-{sprache}-dunkel.png") }); await dunkel.Context.CloseAsync();
        }
    }
}
