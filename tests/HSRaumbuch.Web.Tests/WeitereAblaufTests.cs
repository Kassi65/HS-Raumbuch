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
    public async Task Ansicht3d_DrehenZoomenAktualisierenUndReiterwechsel()
    {
        var s = await server.Anmelden(); var fehler = new List<string>(); s.PageError += (_, e) => fehler.Add(e); s.Console += (_, m) => { if (m.Type == "error") fehler.Add(m.Text); };
        await Oeffnen(s, server.Adresse + "/projekt/1/raum/6?reiter=3d");
        var bild = s.Locator(".raum3d canvas"); await Expect(bild).ToBeVisibleAsync(); await Expect(s.Locator(".hinweisband")).ToBeHiddenAsync();
        async Task<string> Aufnahme() { await s.WaitForTimeoutAsync(300); return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(await bild.ScreenshotAsync())); }
        var start = await Aufnahme(); Assert.Equal(start, await Aufnahme()); // ohne Eingabe ruhig
        await s.Locator("label.haken input").UncheckAsync(); var ohne = await Aufnahme(); Assert.NotEqual(start, ohne); await s.Locator("label.haken input").CheckAsync(); Assert.Equal(start, await Aufnahme());
        foreach (var knopf in new[] { "Nach links drehen", "Vergrößern", "Von oben" }) { await Knopf(s, knopf).ClickAsync(); Assert.NotEqual(start, await Aufnahme()); await Knopf(s, "Ansicht zurücksetzen").ClickAsync(); Assert.Equal(start, await Aufnahme()); }
        var k = (await bild.BoundingBoxAsync())!; await s.Mouse.MoveAsync(k.X + k.Width / 2, k.Y + k.Height / 2);
        await s.Mouse.WheelAsync(0, -300); var gezoomt = await Aufnahme(); Assert.NotEqual(start, gezoomt);
        await s.Mouse.DownAsync(); await s.Mouse.MoveAsync(k.X + k.Width / 2 + 120, k.Y + k.Height / 2 + 20, new() { Steps = 4 }); await s.Mouse.UpAsync(); Assert.NotEqual(gezoomt, await Aufnahme());
        await Knopf(s, "Ansicht zurücksetzen").ClickAsync(); start = await Aufnahme();
        // Änderung in einer anderen Sitzung erscheint ohne Neuladen
        var a = await server.Anmelden(); await Oeffnen(a, server.Adresse + "/projekt/1/raum/6?reiter=architektur");
        await a.GetByLabel("Bodenfarbe").FillAsync("RAL 5010"); await a.Keyboard.PressAsync("Tab"); await Knopf(a, "Speichern").ClickAsync(); await Expect(a.Locator(".hs-aktionen .meldung")).ToContainTextAsync("Gespeichert"); await a.Context.CloseAsync();
        await s.WaitForTimeoutAsync(500); Assert.NotEqual(start, await Aufnahme());
        for (var i = 0; i < 20; i++) { await s.Locator(i % 2 == 0 ? "#reiter-verlauf" : "#reiter-3d").ClickAsync(); if (i % 4 == 1) await Expect(bild).ToHaveCountAsync(1); } // Browser erlauben nur etwa 16 offene Zeichenflächen
        await Expect(bild).ToHaveCountAsync(1); Assert.Empty(fehler);
        await s.Context.CloseAsync();
    }

    [Fact]
    public async Task Ausschreibung_AnlegenHerunterladenUndAngebotUebernehmen()
    {
        var s = await server.Anmelden(); await Oeffnen(s, server.Adresse + "/projekt/1/kosten?reiter=ausschreibung");
        await Knopf(s, "Neue Ausschreibung …").ClickAsync(); await s.Locator("#an").FillAsync("Bodenbelag Los 1");
        await s.Locator("dialog label", new() { HasText = "Boden" }).First.Locator("input").CheckAsync(); await Bild(s, "d-ausschreibung");
        await Knopf(s, "Ausschreibung anlegen").ClickAsync(); await Expect(s.Locator("dialog")).ToHaveCountAsync(0);
        var zeile = s.Locator("tbody tr", new() { HasText = "Bodenbelag Los 1" }); await Expect(zeile).ToBeVisibleAsync();
        await s.SelectOptionAsync("#fassung", "3.4"); await Expect(zeile.Locator("a").First).ToHaveAttributeAsync("href", new Regex(@"/83\?fassung=3\.4$"));
        await s.SelectOptionAsync("#fassung", "3.3"); await Expect(zeile.Locator("a").First).ToHaveAttributeAsync("href", new Regex(@"/83\?fassung=3\.3$"));
        var laden = await s.RunAndWaitForDownloadAsync(() => zeile.Locator("a").First.ClickAsync()); Assert.EndsWith("Bodenbelag Los 1.x83", laden.SuggestedFilename);
        var x83 = await File.ReadAllTextAsync((await laden.PathAsync())!); Assert.DoesNotContain("<UP>", x83);
        var adresse = server.Adresse + await zeile.Locator("a").First.GetAttributeAsync("href");
        Assert.Contains("<UP>", await (await s.APIRequest.GetAsync(adresse.Replace("/83?", "/82?"))).TextAsync()); Assert.Equal(404, (await s.APIRequest.GetAsync(adresse.Replace("/83?", "/84?"))).Status);

        // Aus der Anfrage ein Angebot machen: erste Position 77,77 €, die übrigen nicht angeboten
        var i = 0; var x84 = Regex.Replace(x83.Replace("DA83/", "DA84/").Replace("<DP>83<", "<DP>84<"), "<QU>[^<]*</QU>", m => m.Value + (i++ == 0 ? "<UP>77.770</UP>" : ""));
        async Task Waehlen(string name, string inhalt)
        {
            for (var n = 0; n < 100 && !await s.EvaluateAsync<bool>("document.querySelector('#x84')?._blazorInputFileNextFileId !== undefined"); n++) await s.WaitForTimeoutAsync(50);
            await s.SetInputFilesAsync("#x84", new FilePayload { Name = name, MimeType = "application/xml", Buffer = System.Text.Encoding.UTF8.GetBytes(inhalt) });
        }
        await zeile.GetByText("Angebot einlesen …").ClickAsync(); await Waehlen("falsch.x83", x83); await Expect(s.Locator("dialog")).ToContainTextAsync("kein Angebot");
        await Waehlen("angebot.x84", x84); await Expect(s.Locator("dialog tbody tr").First).ToContainTextAsync("77,77"); await Bild(s, "d-angebot");
        await Expect(s.Locator("dialog .haupt")).ToBeDisabledAsync(); await Expect(s.Locator("dialog tbody input")).ToHaveCountAsync(1); // nichts ist vorgewählt
        await s.Locator("dialog tbody input").CheckAsync(); await s.Locator("dialog .haupt").ClickAsync(); await Expect(s.Locator("dialog")).ToHaveCountAsync(0);
        await Oeffnen(s, server.Adresse + "/projekt/1/kosten?reiter=preise"); await Expect(s.Locator("tbody")).ToContainTextAsync("77,77");
        await Oeffnen(s, server.Adresse + "/projekt/1/kosten?reiter=ausschreibung"); await zeile.GetByRole(AriaRole.Button, new() { NameRegex = new("^Löschen") }).ClickAsync(); await Knopf(s, "Endgültig löschen").ClickAsync(); await Expect(zeile).ToHaveCountAsync(0);
        Assert.Equal(404, (await s.APIRequest.GetAsync(adresse)).Status);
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

/// <summary>Bildschirmfotos für README-Dateien und Handbuch: HSRB_DOKUBILDER=&lt;Ordner docs&gt; setzen.</summary>
[Collection("Server")]
public sealed class Dokubilder(Server server)
{
    private static readonly (string Name, string Seite)[] Handbuchbilder = [("projekt", "/projekt/1"), ("raum-uebersicht", "/projekt/1/raum/2?reiter=uebersicht"), ("raum-3d", "/projekt/1/raum/2?reiter=3d"), ("raum-architektur", "/projekt/1/raum/2?reiter=architektur"), ("raum-hls", "/projekt/1/raum/2?reiter=hls"),
        ("raum-abnahme", "/projekt/1/raum/3?reiter=abnahme"), ("bedarf", "/projekt/1/bedarf"), ("kosten", "/projekt/1/kosten"), ("entwicklung", "/projekt/1/entwicklung"), ("baustelle", "/projekt/1/baustelle"), ("termine", "/projekt/1/baustelle?reiter=termine"),
        ("wartung", "/projekt/1/wartung"), ("listen", "/projekt/1/listen/Raum"), ("ausgabe", "/projekt/1/ausgabe"), ("kataloge", "/kataloge")];

    [Fact]
    public async Task Aufnehmen()
    {
        if (Environment.GetEnvironmentVariable("HSRB_DOKUBILDER") is not { Length: > 0 } ordner) return;
        await server.Browser();
        await Task.WhenAll(new[] { "de", "en", "es", "fr" }.Select(async sprache =>
        {
            var hell = await server.Anmelden(sprache, breite: 1280, hoehe: 800);
            await hell.GotoAsync(server.Adresse + "/projekt/1/raum/2?reiter=architektur"); await hell.WaitForSelectorAsync("[role=tabpanel] input");
            await hell.ScreenshotAsync(new() { Path = Path.Combine(ordner, $"screenshot-{sprache}-hell.png") });
            await Handbuchseiten(hell, sprache); await hell.Context.CloseAsync();
            var dunkel = await server.Anmelden(sprache, farben: ColorScheme.Dark, breite: 1280, hoehe: 800);
            await dunkel.GotoAsync(server.Adresse + "/projekt/1/listen/Raum"); await dunkel.WaitForSelectorAsync("tbody a");
            await dunkel.ScreenshotAsync(new() { Path = Path.Combine(ordner, $"screenshot-{sprache}-dunkel.png") }); await dunkel.Context.CloseAsync();
        }));
    }

    private async Task Handbuchseiten(IPage s, string sprache)
    {
        var ziel = Directory.CreateDirectory(Path.Combine(HandbuchTests.Wurzel, "src", "HSRaumbuch.Web", "wwwroot", "handbuch", sprache)).FullName;
        async Task Bild(string name) { await s.WaitForTimeoutAsync(400); await s.ScreenshotAsync(new() { Path = Path.Combine(ziel, name + ".png") }); }
        static FilePayload Datei(string name, string inhalt) => new() { Name = name, MimeType = "text/plain", Buffer = System.Text.Encoding.UTF8.GetBytes(inhalt) };
        async Task Vorschau(string name) { await s.Locator(".hs-karte .hs-knopf.haupt").ClickAsync(); await s.WaitForSelectorAsync(".hs-aktionen .hs-knopf.haupt"); await Bild(name); }
        foreach (var (name, seite) in Handbuchbilder) { await s.GotoAsync(server.Adresse + seite); await s.WaitForSelectorAsync(seite.Contains("/raum/") ? "[role=tabpanel]" : "main .hs-karte, main table"); if (name == "raum-3d") { await s.WaitForSelectorAsync(".raum3d canvas"); await s.Locator(".raum3d").ScrollIntoViewIfNeededAsync(); } await Bild(name); }

        await s.GotoAsync(server.Adresse + "/projekt/1/import?reiter=liste"); await s.WaitForSelectorAsync("#xl");
        await Server.DateiWaehlen(s, Datei("raeume.csv", sprache switch
        {
            "de" => "Raum-Nr.;Raumname;Fläche m2;Lichte Höhe (m);Etage;Farbe\n0.1.2;Büro 1;18,5;2,80;EG;grau\n0.3.1;Teeküche;12,4;2,80;EG;weiß\n0.3.2;Lager;9,0;2,80;EG;weiß\n",
            "en" => "Room no.;Room name;Net area m2;Height (m);Floor;Colour\n0.1.2;Office 1;18.5;2.80;EG;grey\n0.3.1;Kitchenette;12.4;2.80;EG;white\n0.3.2;Storage;9.0;2.80;EG;white\n",
            "es" => "Número;Nombre;Superficie m2;Altura (m);Planta;Color\n0.1.2;Oficina 1;18,5;2,80;EG;gris\n0.3.1;Cocina;12,4;2,80;EG;blanco\n0.3.2;Almacén;9,0;2,80;EG;blanco\n",
            _ => "Numéro;Nom;Surface m2;Hauteur (m);Niveau;Couleur\n0.1.2;Bureau 1;18,5;2,80;EG;gris\n0.3.1;Cuisine;12,4;2,80;EG;blanc\n0.3.2;Dépôt;9,0;2,80;EG;blanc\n"
        }));
        await s.WaitForSelectorAsync("#kopf"); await Vorschau("import-liste");

        await s.GotoAsync(server.Adresse + "/projekt/1/import?reiter=dxf"); await s.WaitForSelectorAsync("#xl");
        static string Raum(double x, double b, string nr, string name) => FormattableString.Invariant($"0\nLWPOLYLINE\n8\nA-ROOM\n90\n4\n70\n1\n10\n{x}\n20\n0\n10\n{x + b}\n20\n0\n10\n{x + b}\n20\n5\n10\n{x}\n20\n5\n0\nTEXT\n8\nA-TEXT\n10\n{x + 1}\n20\n3\n1\n{nr}\n0\nTEXT\n8\nA-TEXT\n10\n{x + 1}\n20\n2\n1\n{name}\n");
        await Server.DateiWaehlen(s, Datei("EG.dxf", "0\nSECTION\n2\nENTITIES\n" + Raum(0, 3.6, "0.4.1", "Archiv") + Raum(3.7, 4.2, "0.4.2", "Studio") + "0\nENDSEC\n0\nEOF\n"));
        await s.WaitForSelectorAsync("#umriss"); await s.Locator("#hoehe").FillAsync("2800"); await s.Locator("main .haken input").Last.CheckAsync(); await Vorschau("import-dxf");

        // Ordner, Rechnername und Fingerabdruck dieses Rechners gehören nicht ins Handbuch
        await s.GotoAsync(server.Adresse + "/benutzer"); await s.WaitForSelectorAsync(".zertifikat");
        await s.EvaluateAsync("""
            () => { for (const p of document.querySelectorAll('main p')) if (p.textContent.includes(':\\')) p.textContent = p.textContent.replace(/[A-Z]:\\\S+/, 'C:\\ProgramData\\HubeSoft\\HS-Raumbuch\\backup.');
                    const d = document.querySelectorAll('.zertifikat dd'); d[0].textContent = 'SERVER01'; d[2].textContent = '3F:A1:…:9C'; }
            """);
        await Bild("benutzer");

        var k = await (await server.Browser()).NewContextAsync(new() { IgnoreHTTPSErrors = true, Locale = sprache, ViewportSize = new() { Width = 1280, Height = 800 } });
        await k.AddCookiesAsync([new() { Name = ".AspNetCore.Culture", Value = Uri.EscapeDataString($"c={sprache}|uic={sprache}"), Url = server.Adresse, Secure = true }]);
        var a = await k.NewPageAsync(); await a.GotoAsync(server.Adresse + "/anmelden"); await a.WaitForSelectorAsync("#name"); await a.ScreenshotAsync(new() { Path = Path.Combine(ziel, "anmelden.png") }); await k.CloseAsync();
    }
}
