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

    /// <summary>Zwei Geschosse mit je einem Raum (6 × 4 × 2,8 m) und einer Bodenplatte, weit vom Nullpunkt. Der obere Raum hat nur eine Grundrisslinie.</summary>
    private static string Modell()
    {
        const double ost = 500000000, nord = 5700000000; string P(double z) => FormattableString.Invariant($"{z:0.0}");
        return "ISO-10303-21;\nHEADER;\nFILE_DESCRIPTION((''),'2;1');\nFILE_NAME('','',(''),(''),'','','');\nFILE_SCHEMA(('IFC4'));\nENDSEC;\nDATA;\n"
            + "#1=IFCSIUNIT(*,.LENGTHUNIT.,.MILLI.,.METRE.);\n#2=IFCUNITASSIGNMENT((#1));\n#3=IFCPROJECT('0000000000000000000001',$,'P',$,$,$,$,(#16),#2);\n#4=IFCCARTESIANPOINT((0.,0.,0.));\n#5=IFCDIRECTION((0.,0.,1.));\n#7=IFCAXIS2PLACEMENT3D(#4,$,$);\n#8=IFCLOCALPLACEMENT($,#7);\n#16=IFCGEOMETRICREPRESENTATIONCONTEXT($,'Model',3,0.01,#7,$);\n"
            + "#9=IFCBUILDING('0000000000000000000002',$,'MH',$,$,#8,$,'Modellhaus',.ELEMENT.,$,$,$);\n#10=IFCBUILDINGSTOREY('0000000000000000000003',$,'EG',$,$,#8,$,'Erdgeschoss',.ELEMENT.,0.);\n#11=IFCBUILDINGSTOREY('0000000000000000000004',$,'OG',$,$,#8,$,'Obergeschoss',.ELEMENT.,3000.);\n#12=IFCRELAGGREGATES('0000000000000000000005',$,$,$,#9,(#10,#11));\n#13=IFCRELAGGREGATES('0000000000000000000006',$,$,$,#3,(#9));\n"
            + "#31=IFCCARTESIANPOINT((0.,0.));\n#32=IFCAXIS2PLACEMENT2D(#31,$);\n#33=IFCRECTANGLEPROFILEDEF(.AREA.,$,#32,6000.,4000.);\n#34=IFCRECTANGLEPROFILEDEF(.AREA.,$,#32,7000.,5000.);\n#35=IFCPOLYLINE((#36,#37,#38,#39,#36));\n#36=IFCCARTESIANPOINT((-3000.,-2000.));\n#37=IFCCARTESIANPOINT((3000.,-2000.));\n#38=IFCCARTESIANPOINT((3000.,2000.));\n#39=IFCCARTESIANPOINT((-3000.,2000.));\n"
            + string.Concat(new[] { (N: 100, Z: 0.0, G: 10, Nr: "M-001"), (N: 200, Z: 3000.0, G: 11, Nr: "M-101") }.Select(g =>
                $"#{g.N}=IFCCARTESIANPOINT(({P(ost)},{P(nord)},{P(g.Z)}));\n#{g.N + 1}=IFCAXIS2PLACEMENT3D(#{g.N},$,$);\n#{g.N + 2}=IFCLOCALPLACEMENT(#8,#{g.N + 1});\n#{g.N + 3}=IFCCARTESIANPOINT(({P(ost)},{P(nord)},{P(g.Z - 200)}));\n#{g.N + 4}=IFCAXIS2PLACEMENT3D(#{g.N + 3},$,$);\n#{g.N + 5}=IFCLOCALPLACEMENT(#8,#{g.N + 4});\n"
                + (g.N == 100 ? $"#{g.N + 6}=IFCEXTRUDEDAREASOLID(#33,#7,#5,2800.);\n#{g.N + 7}=IFCSHAPEREPRESENTATION(#16,'Body','SweptSolid',(#{g.N + 6}));\n" : $"#{g.N + 6}=IFCGEOMETRICCURVESET((#35));\n#{g.N + 7}=IFCSHAPEREPRESENTATION(#16,'FootPrint','GeometricCurveSet',(#{g.N + 6}));\n")
                + $"#{g.N + 8}=IFCPRODUCTDEFINITIONSHAPE($,$,(#{g.N + 7}));\n#{g.N + 9}=IFCSPACE('00000000000000000000{g.N / 10}',$,'{g.Nr}',$,$,#{g.N + 2},#{g.N + 8},'Modellraum',.ELEMENT.,.INTERNAL.,$);\n#{g.N + 10}=IFCRELAGGREGATES('00000000000000000001{g.N / 10}',$,$,$,#{g.G},(#{g.N + 9}));\n"
                + $"#{g.N + 11}=IFCEXTRUDEDAREASOLID(#34,#7,#5,200.);\n#{g.N + 12}=IFCSHAPEREPRESENTATION(#16,'Body','SweptSolid',(#{g.N + 11}));\n#{g.N + 13}=IFCPRODUCTDEFINITIONSHAPE($,$,(#{g.N + 12}));\n#{g.N + 14}=IFCSLAB('00000000000000000002{g.N / 10}',$,'Platte',$,$,#{g.N + 5},#{g.N + 13},$,.FLOOR.);\n#{g.N + 15}=IFCRELCONTAINEDINSPATIALSTRUCTURE('00000000000000000003{g.N / 10}',$,$,$,(#{g.N + 14}),#{g.G});\n"))
            + "ENDSEC;\nEND-ISO-10303-21;\n";
    }

    [Fact]
    public async Task Kennzeichen_DoppeltesNenntDenAnderenRaum()
    {
        var s = await server.Anmelden(); var meldung = s.Locator(".hs-aktionen .meldung");
        async Task Eintragen(int raum, string kennzeichen)
        {
            await s.GotoAsync(server.Adresse + $"/projekt/1/raum/{raum}?reiter=architektur"); await s.GetByLabel("Referenzkennzeichen").FillAsync(kennzeichen); await s.GetByLabel("Klassifizierungscode").FillAsync("R-20");
            await Knopf(s, "Speichern").ClickAsync();
        }
        await Eintragen(2, "+A.EG.2"); await Expect(meldung).ToContainTextAsync("Gespeichert"); await Bild(s, "kennzeichen");
        await Eintragen(3, "+A.EG.2"); await Expect(s.Locator("fieldset .fehler")).ToContainTextAsync("trägt schon: Raum 0.1.2"); await Bild(s, "kennzeichen-doppelt");
        await s.GetByLabel("Referenzkennzeichen").FillAsync("+A.EG.3"); await Knopf(s, "Speichern").ClickAsync(); await Expect(meldung).ToContainTextAsync("Gespeichert");
        foreach (var raum in new[] { 2, 3 }) { await s.GotoAsync(server.Adresse + $"/projekt/1/raum/{raum}?reiter=architektur"); foreach (var f in new[] { "Referenzkennzeichen", "Klassifizierungscode" }) await s.GetByLabel(f).FillAsync(""); await Knopf(s, "Speichern").ClickAsync(); await Expect(meldung).ToContainTextAsync("Gespeichert"); }
        await s.GotoAsync(server.Adresse + "/projekt/1"); await Expect(s.GetByLabel("Klassifikationssystem")).ToBeEditableAsync(); await s.Context.CloseAsync();
    }

    [Fact]
    public async Task Modellansicht_AblegenAnzeigenUndRaumOeffnen()
    {
        var s = await server.Anmelden(); var fehler = new List<string>(); s.PageError += (_, e) => fehler.Add(e); s.Console += (_, m) => { if (m.Type is "error" or "warning" && !m.Text.Contains("GPU stall")) fehler.Add(m.Text); };
        await s.GotoAsync(server.Adresse + "/projekt/1/modell"); await Expect(s.Locator("main")).ToContainTextAsync("noch kein Gebäudemodell");
        await s.GetByRole(AriaRole.Link, new() { Name = "Gebäudemodell (IFC)" }).ClickAsync(); await Expect(s.Locator("main")).ToContainTextAsync("aus einem Modell");
        await Server.DateiWaehlen(s, new Microsoft.Playwright.FilePayload { Name = "haus.ifc", MimeType = "application/octet-stream", Buffer = System.Text.Encoding.ASCII.GetBytes(Modell()) });
        await Knopf(s, "Für die Modellansicht speichern").ClickAsync(); await Expect(s.Locator("main")).ToContainTextAsync("Das Modell ist gespeichert.");

        // Noch nicht importiert: Bauteile sind da, Räume nicht verknüpft
        var p = await s.Context.NewPageAsync(); p.PageError += (_, e) => fehler.Add(e); p.Console += (_, m) => { if (m.Type is "error" or "warning" && !m.Text.Contains("GPU stall")) fehler.Add(m.Text); };
        await p.GotoAsync(server.Adresse + "/projekt/1/modell"); await Expect(p.Locator("main")).ToContainTextAsync("0 von 2 Räumen", new() { Timeout = 30000 }); await Expect(p.Locator("#raum")).ToBeDisabledAsync();
        // Nach dem Import erscheinen sie in der offenen Ansicht von selbst
        await Knopf(s, "Vorschau erstellen").ClickAsync(); await Expect(s.Locator("main")).ToContainTextAsync("5 neu"); await Knopf(s, "Übernehmen").ClickAsync(); await Expect(s.Locator(".hs-aktionen .meldung")).ToContainTextAsync("5 Datensätze übernommen");
        await Expect(p.Locator("#raum option")).ToHaveCountAsync(3); await Expect(p.Locator("main")).Not.ToContainTextAsync("von 2 Räumen");

        var bild = p.Locator(".raum3d canvas"); await Expect(bild).ToHaveCountAsync(1); var raum = p.Locator(".modellraum");
        async Task<string> Aufnahme() { await p.WaitForTimeoutAsync(300); return Convert.ToBase64String(await bild.ScreenshotAsync()); }
        // Zählt deutlich geänderte Punkte; die Kantenglättung ist nicht auf den Punkt genau wiederholbar
        async Task<bool> Anders(string a) => await p.EvaluateAsync<int>("""
            async bilder => {
              const [a, b] = await Promise.all(bilder.map(async t => { const i = await createImageBitmap(new Blob([Uint8Array.from(atob(t), z => z.charCodeAt(0))])), c = new OffscreenCanvas(i.width, i.height).getContext('2d'); c.drawImage(i, 0, 0); return c.getImageData(0, 0, i.width, i.height).data; }));
              if (a.length !== b.length) return 1e9; let n = 0; for (let i = 0; i < a.length; i += 4) if (Math.abs(a[i] - b[i]) + Math.abs(a[i + 1] - b[i + 1]) + Math.abs(a[i + 2] - b[i + 2]) > 40) n++; return n;
            }
            """, new[] { a, await Aufnahme() }) > 1000;
        await Knopf(p, "Ansicht zurücksetzen").ClickAsync(); var start = await Aufnahme(); await Bild(p, "modell");
        foreach (var art in new[] { "deckend", "aus" }) { await p.SelectOptionAsync("#bauteile", art); Assert.True(await Anders(start), art); }
        await p.SelectOptionAsync("#bauteile", "durchsichtig"); Assert.False(await Anders(start));
        await p.GetByLabel("Räume zeigen").UncheckAsync(); Assert.True(await Anders(start)); await p.GetByLabel("Räume zeigen").CheckAsync();

        // Klick von oben trifft den oberen Raum, der im Modell keinen Körper hat; ist nur das Erdgeschoss sichtbar, den unteren
        async Task Klick() { await Knopf(p, "Von oben").ClickAsync(); await p.WaitForTimeoutAsync(200); var k = (await bild.BoundingBoxAsync())!; await p.Mouse.ClickAsync(k.X + k.Width / 2, k.Y + k.Height / 2); }
        await Klick(); await Expect(raum).ToContainTextAsync("M-101"); await Expect(p.Locator("#raum option:checked")).ToContainTextAsync("M-101");
        await p.SelectOptionAsync("#geschoss", new SelectOptionValue { Label = "Erdgeschoss" }); await Klick(); await Expect(raum).ToContainTextAsync("M-001");
        // Auswahl in der Liste holt den Raum auch aus einem ausgeblendeten Geschoss
        await p.SelectOptionAsync("#raum", new SelectOptionValue { Label = "M-101 Modellraum" }); await Expect(raum).ToContainTextAsync("M-101"); await Expect(p.Locator("#geschoss")).ToHaveValueAsync(""); await Bild(p, "modell-raum");
        await raum.GetByRole(AriaRole.Link).ClickAsync(); await Expect(p.Locator("h1")).ToContainTextAsync("M-101"); await Expect(p.Locator(".raum3d")).ToHaveCountAsync(0);

        await p.GotoAsync(server.Adresse + "/projekt/1/modell"); await Expect(p.Locator("#raum option")).ToHaveCountAsync(3, new() { Timeout = 30000 }); Assert.Empty(fehler);
        // Modell mit Raumdaten: vorher steht da, welche Räume es betrifft; die abgelegte Datei bleibt gleich
        await Knopf(p, "Modell mit Raumdaten herunterladen").ClickAsync(); var dialog = p.Locator("dialog"); await Expect(dialog).ToContainTextAsync("In beiden, erhalten Raumdaten2"); await Expect(dialog).ToContainTextAsync("Nur im Modell, bleiben unverändert0"); await Bild(p, "d-modell-raumdaten");
        var geladen = await p.RunAndWaitForDownloadAsync(() => dialog.GetByRole(AriaRole.Link, new() { Name = "Modell mit Raumdaten herunterladen" }).ClickAsync()); Assert.StartsWith("haus ", geladen.SuggestedFilename); Assert.EndsWith(".ifc", geladen.SuggestedFilename);
        var angereichert = await File.ReadAllTextAsync((await geladen.PathAsync())!); Assert.StartsWith(Modell()[..Modell().LastIndexOf("\nENDSEC", StringComparison.Ordinal)], angereichert); Assert.Contains("'HSRaumbuch_", angereichert); Assert.Contains("'M-101'", angereichert);
        await Expect(dialog).ToHaveCountAsync(0); Assert.Equal(Modell(), await p.EvaluateAsync<string>("async () => await (await fetch(document.querySelector('.raum3d') && '/modell/1')).text()")); Assert.Empty(fehler);
        // Ohne Anmeldung gibt es die Datei nicht, und nur der Leser darf WebAssembly
        using var http = server.Http(); Assert.Equal(System.Net.HttpStatusCode.Redirect, (await http.GetAsync("/modell/1")).StatusCode); Assert.Equal(System.Net.HttpStatusCode.Redirect, (await http.GetAsync("/modell/1/raumdaten")).StatusCode);
        Assert.DoesNotContain("wasm", string.Join(";", (await http.GetAsync("/anmelden")).Headers.GetValues("Content-Security-Policy")));
        await Knopf(p, "Löschen").ClickAsync(); await Knopf(p, "Endgültig löschen").ClickAsync(); await Expect(p.Locator("main")).ToContainTextAsync("noch kein Gebäudemodell");
        await s.Context.CloseAsync();
    }

    /// <summary>Türen und Fenster des Raumbuchs, die im Modell fehlen: Im Beispielprojekt ist es genau die Tür des Technikraums.</summary>
    [Fact]
    public async Task Modellansicht_ZeigtNurFehlendeBauteile()
    {
        await using var eigener = new Server(); await eigener.InitializeAsync();
        var s = await eigener.Anmelden(breite: 1280, hoehe: 1100); var fehler = new List<string>(); s.PageError += (_, e) => fehler.Add(e);
        await s.GotoAsync(eigener.Adresse + "/projekt/1/import?reiter=ifc"); await s.WaitForSelectorAsync("#xl"); var datei = await File.ReadAllBytesAsync(Path.Combine(HandbuchTests.Wurzel, "tests", "HSRaumbuch.Web.Tests", "Daten", "Musterhaus.ifc"));
        await Server.DateiWaehlen(s, new FilePayload { Name = "Musterhaus.ifc", MimeType = "application/octet-stream", Buffer = datei });
        await Knopf(s, "Für die Modellansicht speichern").ClickAsync(); await Expect(s.Locator("main")).ToContainTextAsync("Das Modell ist gespeichert.");
        await Knopf(s, "Vorschau erstellen").ClickAsync(); await Knopf(s, "Übernehmen").ClickAsync(); await Expect(s.Locator(".hs-aktionen .meldung")).ToContainTextAsync("Datensätze übernommen", new() { Timeout = 30000 });

        await s.GotoAsync(eigener.Adresse + "/projekt/1/modell"); var liste = s.Locator(".nichtimmodell"); await Expect(liste.Locator("summary")).ToHaveTextAsync("Türen und Fenster, die im Modell fehlen: 1", new() { Timeout = 60000 });
        await liste.Locator("summary").ClickAsync(); await Expect(liste.Locator("li")).ToHaveCountAsync(1); await Expect(liste.Locator("li")).ToContainTextAsync("T U.1"); await Expect(liste.Locator("li a")).ToContainTextAsync("U.1.1"); await Expect(liste).Not.ToContainTextAsync("Nicht verglichen");
        // Die Tür ist orange zu sehen, solange das Häkchen gesetzt ist und das Geschoss passt
        async Task<int> Orange()
        {
            await s.WaitForTimeoutAsync(400); var bild = Convert.ToBase64String(await s.Locator(".raum3d canvas").ScreenshotAsync());
            return await s.EvaluateAsync<int>("async t => { const i = await createImageBitmap(new Blob([Uint8Array.from(atob(t), z => z.charCodeAt(0))])), c = new OffscreenCanvas(i.width, i.height).getContext('2d'); c.drawImage(i, 0, 0); const d = c.getImageData(0, 0, i.width, i.height).data; let n = 0; for (let k = 0; k < d.length; k += 4) if (d[k] > 130 && d[k] > 1.5 * d[k + 1] && d[k + 1] > 1.5 * d[k + 2]) n++; return n; }", bild);
        }
        await s.WaitForTimeoutAsync(500); await Bild(s, "modell-unterschied"); Assert.True(await Orange() > 40);
        await s.GetByLabel("Nur im Raumbuch").UncheckAsync(); Assert.True(await Orange() < 10); await s.GetByLabel("Nur im Raumbuch").CheckAsync(); Assert.True(await Orange() > 40);
        var geschosse = s.Locator("#geschoss option"); await s.SelectOptionAsync("#geschoss", new SelectOptionValue { Index = await geschosse.CountAsync() - 1 }); Assert.True(await Orange() < 10); await s.SelectOptionAsync("#geschoss", new SelectOptionValue { Index = 1 }); Assert.True(await Orange() > 40); await Bild(s, "modell-unterschied-ug");
        foreach (var (name, farben, erzwungen) in new[] { ("dunkel", ColorScheme.Dark, ForcedColors.None), ("kontrast", ColorScheme.Dark, ForcedColors.Active) }) { await s.EmulateMediaAsync(new() { ColorScheme = farben, ForcedColors = erzwungen }); await s.WaitForTimeoutAsync(400); await Bild(s, "modell-unterschied-" + name); }
        Assert.Equal(datei, await (await s.APIRequest.GetAsync(eigener.Adresse + "/modell/1")).BodyAsync()); Assert.Empty(fehler);

        // Der Abgleich selbst, mit gedrehtem Haus und den Grenzfällen
        var erg = await s.EvaluateAsync<string[]>("""
            async () => {
              const { vergleichen } = await import('/modell-abgleich.js'), w = 0.4, dreh = (x, y) => [x * Math.cos(w) - y * Math.sin(w), x * Math.sin(w) + y * Math.cos(w)];
              const bau = (art, x0, x1, y0, y1, unten, oben) => ({ art, unten: unten / 1000 - 5, oben: oben / 1000 - 5, punkte: [[x0, y0], [x1, y0], [x1, y1], [x0, y1]].flatMap(p => { const [x, y] = dreh(...p); return [x / 1000 - 100, -y / 1000 - 200]; }) });
              const p = (x, y) => { const [a, b] = dreh(x, y); return { x: a, y: b }; };
              const o = (kennung, art, x, mehr) => ({ kennung, art, lagen: [{ raum: 'r', von: p(x, 0), bis: p(x + 1000, 0), unten: 0, hoehe: 2100, boden: 0, wandhoehe: 2800, dicke: 200, wand: [p(0, 0), p(9000, 0)], lageAngenommen: false, hoeheAngenommen: false, ...mehr }] });
              const lauf = (l, b) => { const e = vergleichen(l, { ursprung: [100, 5, 200], raeume: { r: 1 }, oeffnungen: b }); return e.fehlt.map(f => f.kennung).join(',') + '/' + e.verglichen; };
              const tuer = bau('tuer', 1050, 1950, 60, 140, 0, 2050);
              return [
                lauf([o('gleich', 'tuer', 1000)], [tuer]), lauf([o('art', 'fenster', 1000)], [tuer]), lauf([o('daneben', 'tuer', 3000)], [tuer]), lauf([o('geschoss', 'tuer', 1000, { unten: 3000, boden: 3000 })], [tuer]),
                lauf([o('a', 'tuer', 1000), o('b', 'tuer', 1100)], [tuer]), lauf([o('frei', 'tuer', 5000, { lageAngenommen: true })], [tuer]), lauf([o('frei', 'tuer', 5000, { lageAngenommen: true }), o('fest', 'tuer', 1000)], [tuer]),
                lauf([o('ecke', 'tuer', 1000)], [bau('tuer', 1900, 1980, -950, -50, 0, 2050)]), lauf([o('gegenueber', 'tuer', 1000)], [bau('tuer', 1050, 1950, -4100, -4000, 0, 2050)]), lauf([{ ...o('fremd', 'tuer', 1000), lagen: [{ ...o('', '', 0).lagen[0], raum: 'x' }] }], [tuer]),
                lauf([o('sims', 'fenster', 1000, { unten: 900, hoehe: 600, hoeheAngenommen: true })], [bau('fenster', 1000, 2000, 0, 200, 1900, 2500)]) ];
            }
            """);
        Assert.Equal(["/1", "art/1", "daneben/1", "geschoss/1", "b/2", "/1", "frei/2", "ecke/1", "gegenueber/1", "/0", "/1"], erg);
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
    public async Task EigenesMerkmal_FestlegenAusfuellenVergleichenUndEntfernen()
    {
        var s = await server.Anmelden(); var dialog = s.Locator("dialog"); var meldung = s.Locator(".hs-aktionen .meldung");
        async Task Projekt() { await s.GotoAsync(server.Adresse + "/projekt/1"); await s.WaitForSelectorAsync("main h1"); }
        async Task Gespeichert() { await Knopf(s, "Speichern").ClickAsync(); await Expect(meldung).ToContainTextAsync("Gespeichert"); }
        await Projekt();
        await s.GetByRole(AriaRole.Button, new() { Name = "+ Eigenes Merkmal" }).ClickAsync();
        await dialog.GetByLabel("Name *").FillAsync("Größte Punktlast"); await dialog.GetByLabel("Art", new() { Exact = true }).SelectOptionAsync("Text"); await dialog.GetByLabel("Vergleich mit dem Soll").SelectOptionAsync("Mindestens");
        await dialog.Locator(".haupt").ClickAsync(); await Expect(dialog).ToContainTextAsync("nur bei Zahlen möglich");
        await dialog.GetByLabel("Art", new() { Exact = true }).SelectOptionAsync("Zahl"); await dialog.GetByLabel("Einheit").FillAsync("kN"); await s.Keyboard.PressAsync("Tab"); await Bild(s, "d-merkmal");
        await dialog.Locator(".haupt").ClickAsync(); await Expect(dialog).ToHaveCountAsync(0); await Expect(s.Locator("td", new() { HasText = "GroesstePunktlast" })).ToBeVisibleAsync();
        // Soll am Raumtyp
        await s.Locator("button[aria-label='Bearbeiten: Büro Standard']").ClickAsync(); await dialog.GetByLabel("Größte Punktlast mindestens").FillAsync("3"); await s.Keyboard.PressAsync("Tab"); await Bild(s, "d-raumtyp-merkmale");
        await dialog.Locator(".haupt").ClickAsync(); await Expect(dialog).ToHaveCountAsync(0);
        // Ist am Raum, eine ungültige Zahl wird benannt
        await Oeffnen(s, server.Adresse + "/projekt/1/raum/3?reiter=merkmale"); var feld = s.GetByLabel("Größte Punktlast");
        await feld.FillAsync("viel"); await s.Keyboard.PressAsync("Tab"); await Knopf(s, "Speichern").ClickAsync(); await Expect(meldung).ToContainTextAsync("Größte Punktlast");
        await feld.FillAsync("2,75"); await s.GetByLabel("Sprachalarmierung").SelectOptionAsync("False"); await Gespeichert(); await Expect(feld).ToHaveValueAsync("2,75"); await Bild(s, "raum-merkmale");
        await Oeffnen(s, server.Adresse + "/projekt/1/raum/3?reiter=uebersicht");
        var zeile = s.GetByRole(AriaRole.Region, new() { Name = "Soll-Ist-Vergleich" }).Locator("tr", new() { HasText = "Größte Punktlast mindestens" }); await Expect(zeile).ToContainTextAsync("2,75 kN"); await Expect(zeile).ToContainTextAsync("Abweichung");
        await Oeffnen(s, server.Adresse + "/projekt/1/raum/3?reiter=verlauf"); await Expect(s.Locator("tr", new() { HasText = "Größte Punktlast" }).First).ToContainTextAsync("2,75"); await Expect(s.Locator("tr", new() { HasText = "Sprachalarmierung" }).First).ToContainTextAsync("nein");
        // Belegte Merkmale lassen sich nicht löschen
        async Task Loeschen() { await Projekt(); await s.Locator("button[aria-label='Löschen: Größte Punktlast']").ClickAsync(); await dialog.Locator(".haupt").ClickAsync(); }
        await Loeschen(); await Expect(dialog).ToContainTextAsync("schon Werte gespeichert (2)"); await Knopf(s, "Abbrechen").ClickAsync();
        await Oeffnen(s, server.Adresse + "/projekt/1/raum/3?reiter=merkmale"); await feld.FillAsync(""); await s.GetByLabel("Sprachalarmierung").SelectOptionAsync(""); await Gespeichert();
        await Projekt(); await s.Locator("button[aria-label='Bearbeiten: Büro Standard']").ClickAsync(); await dialog.GetByLabel("Größte Punktlast mindestens").FillAsync(""); await s.Keyboard.PressAsync("Tab"); await dialog.Locator(".haupt").ClickAsync(); await Expect(dialog).ToHaveCountAsync(0);
        await Loeschen(); await Expect(dialog).ToHaveCountAsync(0); await Expect(s.Locator("td", new() { HasText = "GroesstePunktlast" })).ToHaveCountAsync(0);
        await s.Context.CloseAsync();
    }

    [Fact]
    public async Task Raumeinheit_TreppenhausUeberFuenfGeschosse()
    {
        var s = await server.Anmelden(); var dialog = s.Locator("dialog"); var meldung = s.Locator(".hs-aktionen .meldung"); var haupt = dialog.Locator(".haupt");
        async Task Neu(string art, params (string Feld, string Wert)[] werte)
        {
            await s.GetByRole(AriaRole.Button, new() { Name = "+ " + art, Exact = true }).First.ClickAsync();
            foreach (var (f, w) in werte) await dialog.GetByLabel(f).First.FillAsync(w);
            await s.Keyboard.PressAsync("Tab"); await haupt.ClickAsync(); await Expect(dialog).ToHaveCountAsync(0);
        }
        await s.GotoAsync(server.Adresse + "/projekt/1"); await s.WaitForSelectorAsync("main h1");
        await Neu("Gebäude", ("Kurzzeichen", "TW"), ("Name", "Turm West")); await s.Locator(".baum a", new() { HasText = "Turm West" }).ClickAsync(); await Expect(s.Locator("main h1")).ToContainTextAsync("Turm West"); var gebaeude = s.Url;
        foreach (var (i, k) in new[] { "UG", "EG", "1OG", "2OG", "3OG" }.Index()) await Neu("Geschoss", ("Kurzzeichen", k), ("Name", k), ("Höhenlage", ((i - 1) * 3200).ToString()));
        await Neu("Raumeinheit", ("Kurzzeichen", "TH-07"), ("Name", "Fluchttreppenhaus"), ("Lichte Höhe mindestens", "2500"));
        await s.WaitForURLAsync("**/raumeinheit/*"); var seite = s.Url; await Expect(s.Locator("main")).ToContainTextAsync("Noch keine Räume zugeordnet");

        // Je Geschoss ein Raum, die Nummern sind vorgeschlagen und änderbar
        await Knopf(s, "Räume je Geschoss anlegen").ClickAsync(); await Expect(dialog.Locator("tbody tr")).ToHaveCountAsync(5); await Expect(dialog.GetByLabel("3OG 3OG").Last).ToHaveValueAsync("TH-07-3OG"); await Bild(s, "d-geschossraeume");
        await haupt.ClickAsync(); await Expect(dialog).ToHaveCountAsync(0); await Expect(s.Locator("main")).ToContainTextAsync("5 Räume angelegt.");
        var raeume = s.GetByRole(AriaRole.Region, new() { Name = "Räume von unten nach oben" }).Locator("tbody tr"); await Expect(raeume).ToHaveCountAsync(5);
        Assert.Equal(["TH-07-UG", "TH-07-EG", "TH-07-1OG", "TH-07-2OG", "TH-07-3OG"], await raeume.Locator("a").AllInnerTextsAsync());
        await Expect(s.Locator("dl.werte")).ToContainTextAsync("UG – 3OG");

        // Der Brandschutz wird einmal für alle Räume vorgegeben
        await s.GetByLabel("Brandschutz gefordert").SelectOptionAsync("F 90"); await Knopf(s, "Speichern").ClickAsync(); await Expect(meldung).ToContainTextAsync("Gespeichert"); await Expect(raeume.First).ToContainTextAsync("2 noch ohne Istwert");
        await raeume.Nth(4).Locator("a").ClickAsync(); await s.WaitForURLAsync("**/raum/*"); var raum = s.Url.Split('?')[0];
        await Oeffnen(s, raum + "?reiter=architektur"); await s.GetByLabel("Lichte Höhe", new() { Exact = false }).First.FillAsync("2900"); await s.Keyboard.PressAsync("Tab"); await Knopf(s, "Speichern").ClickAsync(); await Expect(meldung).ToContainTextAsync("Gespeichert");
        await Oeffnen(s, raum + "?reiter=schutz"); await s.GetByLabel("Brandschutz", new() { Exact = true }).SelectOptionAsync("F 30"); await Knopf(s, "Speichern").ClickAsync(); await Expect(meldung).ToContainTextAsync("Gespeichert");
        await Oeffnen(s, raum + "?reiter=uebersicht"); var zeile = s.GetByRole(AriaRole.Region, new() { Name = "Soll-Ist-Vergleich" }).Locator("tr", new() { HasText = "Brandschutz gefordert" });
        await Expect(zeile).ToContainTextAsync("Raumeinheit"); await Expect(zeile).ToContainTextAsync("Abweichung"); await Bild(s, "raum-einheit");

        // Gemeinsame Ausstattung mit Wartung steht an der Einheit und im Raum nur zum Lesen
        await s.Locator(".kopfzeile a", new() { HasText = "TH-07" }).ClickAsync(); await Expect(s.Locator("dl.werte")).ToContainTextAsync("15.700 mm"); await Expect(raeume.Nth(4)).ToContainTextAsync("1 Abweichungen vom Soll");
        await Neu("Ausstattung", ("Bezeichnung", "Rauchabzugsanlage"), ("Wartungsintervall", "365")); await Neu("Wartung", ("Datum", "2026-02-01"), ("Beschreibung", "Jahresprüfung"));
        await Expect(s.Locator("main")).ToContainTextAsync("Jahresprüfung"); await Bild(s, "raumeinheit-neu");
        await Oeffnen(s, raum + "?reiter=ausstattung"); await Expect(s.Locator("main")).ToContainTextAsync("Gehört zu TH-07 Fluchttreppenhaus"); await Expect(s.Locator("button[aria-label='Ansehen: Rauchabzugsanlage']")).ToBeVisibleAsync();
        await s.GotoAsync(server.Adresse + "/projekt/1/wartung"); await Expect(s.Locator("main")).ToContainTextAsync("TH-07 Fluchttreppenhaus");

        // Mit Räumen lässt sich die Einheit nicht löschen; das Gebäude nennt vorher, was mit verschwindet
        await s.GotoAsync(gebaeude); await s.Locator("button[aria-label^='Löschen: '][aria-label*='TH-07']").First.ClickAsync(); await haupt.ClickAsync(); await Expect(dialog).ToContainTextAsync("Es sind noch Räume zugeordnet"); await Knopf(s, "Abbrechen").ClickAsync();
        await s.GotoAsync(server.Adresse + "/projekt/1"); await s.Locator("button[aria-label^='Löschen: '][aria-label*='Turm West']").ClickAsync(); await Expect(dialog).ToContainTextAsync("1 × Raumeinheit"); await haupt.ClickAsync(); await Expect(dialog).ToHaveCountAsync(0);
        await s.GotoAsync(seite); await Expect(s.Locator("main")).Not.ToContainTextAsync("Fluchttreppenhaus"); await s.Context.CloseAsync();
    }

    [Fact]
    public async Task SollUndIst_BleibenGetrennt()
    {
        var s = await server.Anmelden();
        ILocator Soll(string feld) => s.GetByRole(AriaRole.Region, new() { Name = "Soll-Ist-Vergleich" }).Locator("tr", new() { HasText = feld });
        // Die Übersicht rechnet mit den Raumteilen, auch wenn das Formular geladen ist
        await s.GotoAsync(server.Adresse + "/projekt/1/raum/2?reiter=uebersicht");
        await Expect(Soll("Steckdosen mindestens")).ToContainTextAsync("8"); await Expect(Soll("Steckdosen mindestens")).ToContainTextAsync("erfüllt");
        await s.WaitForTimeoutAsync(500); // nach dem zweiten Zeichnen steht die Arbeitskopie bereit
        await Expect(Soll("Beleuchtungsstärke mindestens")).ToContainTextAsync("erfüllt"); await Expect(s.Locator("dl.werte")).ToContainTextAsync("1.150 W"); await Expect(s.Locator("[role=tabpanel]")).ToContainTextAsync("Alle Anforderungen sind erfüllt");
        // Erzeugter Raum: Das Soll kommt aus Bedarf und Raumtyp, das Ist ist offen
        await s.GotoAsync(server.Adresse + "/projekt/1/bedarf");
        await s.Locator("button[aria-label='Räume erzeugen: Labor']").ClickAsync();
        await s.FillAsync("#ep", "9.9"); await s.Keyboard.PressAsync("Tab"); await Expect(s.Locator("dialog")).ToContainTextAsync("9.9.1");
        await s.Locator("dialog .haupt").ClickAsync(); await Expect(s.Locator("dialog")).ToHaveCountAsync(0);
        await Expect(s.Locator("tr", new() { HasText = "davon 1 ohne Fläche" })).ToContainTextAsync("Labor");
        await s.GotoAsync(server.Adresse + "/projekt/1/listen/Raum"); await s.GetByRole(AriaRole.Link, new() { Name = "9.9.1" }).First.ClickAsync(); await s.WaitForSelectorAsync("[role=tabpanel]");
        var raum = new Uri(s.Url).AbsolutePath;
        await s.GotoAsync(server.Adresse + raum + "?reiter=uebersicht");
        await Expect(Soll("Fläche mindestens")).ToContainTextAsync("40,00 m²"); await Expect(Soll("Fläche mindestens")).ToContainTextAsync("Bedarf"); await Expect(Soll("Fläche mindestens")).ToContainTextAsync("offen");
        await Expect(s.Locator("[role=tabpanel] .hs-status.ok")).ToHaveCountAsync(0);

        // Eigenes Soll geht vor; Ja/Nein kennt „nicht angegeben“
        await s.GotoAsync(server.Adresse + raum + "?reiter=architektur"); await s.WaitForSelectorAsync("[role=tabpanel]");
        await s.GetByLabel("Fläche mindestens").FillAsync("20"); await s.GetByLabel("Netto-Raumfläche").FillAsync("25"); await s.Keyboard.PressAsync("Tab");
        await Knopf(s, "Speichern").ClickAsync(); await Expect(s.Locator(".hs-aktionen .meldung")).ToContainTextAsync("Gespeichert");
        await s.GotoAsync(server.Adresse + raum + "?reiter=hls"); await s.WaitForSelectorAsync("[role=tabpanel]");
        var kuehlung = s.GetByLabel("Kühlung vorhanden"); await Expect(kuehlung).ToHaveValueAsync("");
        await kuehlung.SelectOptionAsync("False"); await Knopf(s, "Speichern").ClickAsync(); await Expect(s.Locator(".hs-aktionen .meldung")).ToContainTextAsync("Gespeichert");
        await s.GotoAsync(server.Adresse + raum + "?reiter=uebersicht");
        await Expect(Soll("Fläche mindestens")).ToContainTextAsync("erfüllt"); await Expect(Soll("Kühlung gefordert")).ToContainTextAsync("Abweichung");
        await s.GotoAsync(server.Adresse + raum + "?reiter=hls"); await s.WaitForSelectorAsync("[role=tabpanel]"); await Expect(kuehlung).ToHaveValueAsync("False");
        await kuehlung.SelectOptionAsync(""); await Knopf(s, "Speichern").ClickAsync(); await Expect(s.Locator(".hs-aktionen .meldung")).ToContainTextAsync("Gespeichert");
        await s.GotoAsync(server.Adresse + raum + "?reiter=uebersicht"); await Expect(Soll("Kühlung gefordert")).ToContainTextAsync("offen");
        // Aufräumen: Andere Tests zählen Räume
        await Knopf(s, "Löschen").First.ClickAsync(); await s.Locator("dialog .haupt").ClickAsync(); await Expect(s.Locator("dialog")).ToHaveCountAsync(0);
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
        ("raumeinheit", "/projekt/1/raumeinheit/1"), ("raum-abnahme", "/projekt/1/raum/3?reiter=abnahme"), ("bedarf", "/projekt/1/bedarf"), ("kosten", "/projekt/1/kosten"), ("entwicklung", "/projekt/1/entwicklung"), ("baustelle", "/projekt/1/baustelle"), ("termine", "/projekt/1/baustelle?reiter=termine"),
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
        await Modellbilder(ordner); // zuletzt, der Import ändert das Beispielprojekt
    }

    /// <summary>Modellansicht mit dem erfundenen Musterhaus, dessen Räume zum Beispielprojekt passen. Die Webseite des Projekts zeigt diese Bilder.</summary>
    private async Task Modellbilder(string ordner)
    {
        var s = await server.Anmelden(); await s.GotoAsync(server.Adresse + "/projekt/1/import?reiter=ifc"); await s.WaitForSelectorAsync("#xl");
        await Server.DateiWaehlen(s, new FilePayload { Name = "Musterhaus.ifc", MimeType = "application/octet-stream", Buffer = await File.ReadAllBytesAsync(Path.Combine(HandbuchTests.Wurzel, "tests", "HSRaumbuch.Web.Tests", "Daten", "Musterhaus.ifc")) });
        await s.GetByRole(AriaRole.Button, new() { Name = "Für die Modellansicht speichern" }).ClickAsync(); await Assertions.Expect(s.Locator("main")).ToContainTextAsync("Das Modell ist gespeichert.");
        await s.GetByRole(AriaRole.Button, new() { Name = "Vorschau erstellen" }).ClickAsync(); await s.GetByRole(AriaRole.Button, new() { Name = "Übernehmen", Exact = true }).ClickAsync();
        await Assertions.Expect(s.Locator(".hs-aktionen .meldung")).ToContainTextAsync("übernommen"); await s.Context.CloseAsync();
        await Task.WhenAll(new[] { "de", "en", "es", "fr" }.Select(async sprache =>
        {
            var m = await server.Anmelden(sprache, breite: 1280, hoehe: 960); await m.GotoAsync(server.Adresse + "/projekt/1/modell");
            await Assertions.Expect(m.Locator("#raum option")).ToHaveCountAsync(16, new() { Timeout = 60000 });
            for (var i = 0; i < 2; i++) await m.Locator(".knoepfe button").Nth(2).ClickAsync(); // vergrößern
            foreach (var art in new[] { "deckend", "durchsichtig" }) { await m.SelectOptionAsync("#bauteile", art); await m.WaitForTimeoutAsync(500); await m.ScreenshotAsync(new() { Path = Path.Combine(ordner, $"modell-{sprache}-{art}.png") }); }
            // Ein Geschoss mit gewähltem Raum
            await m.SelectOptionAsync("#geschoss", new SelectOptionValue { Index = 2 }); await m.SelectOptionAsync("#raum", new SelectOptionValue { Index = 3 }); await m.Locator(".knoepfe button").Nth(5).ClickAsync();
            for (var i = 0; i < 2; i++) await m.Locator(".knoepfe button").Nth(2).ClickAsync();
            await m.WaitForTimeoutAsync(500); await m.ScreenshotAsync(new() { Path = Path.Combine(ordner, $"modell-{sprache}-geschoss.png") });
            await m.Context.CloseAsync();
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
