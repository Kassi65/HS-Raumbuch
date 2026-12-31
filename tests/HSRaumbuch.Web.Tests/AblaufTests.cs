using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace HubeSoft.Raumbuch.Tests;

[Collection("Server")]
public sealed class AblaufTests(Server server)
{
    private const string Raum = "/projekt/1/raum/";

    private static async Task Oeffnen(IPage s, string adresse) { await s.GotoAsync(adresse); await s.WaitForSelectorAsync("[role=tabpanel]"); }
    private static ILocator Knopf(IPage s, string name) => s.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });

    /// <summary>Legt über die Oberfläche ein Konto mit Projektrecht an.</summary>
    /// <summary>„Planung+Kosten“ setzt zusätzlich den Haken für das Kostenrecht.</summary>
    private async Task<string> Konto(string name, string rolle, params string[] ohneFach)
    {
        var s = await server.Anmelden();
        await s.GotoAsync(server.Adresse + "/benutzer");
        await Knopf(s, "Konto anlegen").ClickAsync();
        await s.FillAsync("#bn", name); await s.FillAsync("#ba", "Test " + name);
        var pw = await s.InputValueAsync("#bp");
        await s.Locator("dialog .haupt").ClickAsync();
        await s.Locator("dialog select").First.SelectOptionAsync(new SelectOptionValue { Label = rolle.Replace("+Kosten", "") });
        if (rolle.EndsWith("+Kosten")) await s.Locator("dialog input[aria-label^='Darf Preise und Kosten sehen']").First.CheckAsync();
        foreach (var f in ohneFach) await s.Locator("dialog .haken-liste label", new() { HasText = f }).Locator("input").UncheckAsync();
        await s.Locator("dialog .haupt").ClickAsync();
        await Expect(s.Locator("dialog")).ToHaveCountAsync(0);
        await s.Context.CloseAsync();
        return pw;
    }

    private static async Task Bild(IPage s, string name) { if (Environment.GetEnvironmentVariable("HSRB_BILDER") is { Length: > 0 } o) await s.ScreenshotAsync(new() { Path = Path.Combine(o, name + ".png"), FullPage = true }); }

    [Fact]
    public async Task Konflikt_ZeigtBeideStaendeUndVerliertNichts()
    {
        var pw = await Konto("anna", "Verwaltung");
        var a = await server.Anmelden(); var b = await server.Anmelden("en", "anna", pw);
        foreach (var s in new[] { a, b }) await Oeffnen(s, server.Adresse + Raum + "5?reiter=architektur");
        await Expect(a.Locator(".hinweisband")).ToContainTextAsync("Test anna");
        // b beginnt zu tippen, a speichert zuerst
        await b.GetByLabel("Floor colour").FillAsync("RAL 1111"); await b.GetByLabel("Ceiling colour").FillAsync("RAL 2222"); await b.Keyboard.PressAsync("Tab");
        await a.GetByLabel("Bodenfarbe").FillAsync("RAL 3333"); await a.GetByLabel("Arbeitsplätze").FillAsync("7"); await a.Keyboard.PressAsync("Tab");
        await Knopf(a, "Speichern").ClickAsync();
        await Expect(a.Locator(".hs-aktionen .meldung")).ToContainTextAsync("Gespeichert");
        await Expect(b.Locator(".hinweisband", new() { HasText = "changed this room" })).ToBeVisibleAsync();
        await Expect(b.GetByLabel("Floor colour")).ToHaveValueAsync("RAL 1111"); // Eingabe bleibt
        await Knopf(b, "Save").ClickAsync();
        var dialog = b.Locator("dialog");
        await Expect(dialog).ToContainTextAsync("RAL 1111"); await Expect(dialog).ToContainTextAsync("RAL 3333"); await Expect(dialog).ToContainTextAsync("RAL 2222");
        await Expect(dialog.Locator(".haupt")).ToBeDisabledAsync(); // beidseitig geänderte Bodenfarbe braucht eine Entscheidung
        await dialog.Locator("tr", new() { HasText = "Floor colour" }).Locator("input").Nth(0).CheckAsync();
        await dialog.Locator(".haupt").ClickAsync();
        await Expect(b.Locator("dialog")).ToHaveCountAsync(0);
        await Oeffnen(a, server.Adresse + Raum + "5?reiter=architektur");
        await Expect(a.GetByLabel("Bodenfarbe")).ToHaveValueAsync("RAL 1111"); await Expect(a.GetByLabel("Deckenfarbe")).ToHaveValueAsync("RAL 2222"); await Expect(a.GetByLabel("Arbeitsplätze")).ToHaveValueAsync("7");
        await a.Context.CloseAsync(); await b.Context.CloseAsync();
    }

    [Fact]
    public async Task Leser_SiehtAllesUndKannNichtsAendern()
    {
        var pw = await Konto("leser", "Lesen");
        var s = await server.Anmelden("de", "leser", pw);
        await Oeffnen(s, server.Adresse + Raum + "3?reiter=architektur");
        await Expect(s.GetByLabel("Bezeichnung")).Not.ToBeEditableAsync();
        await Expect(Knopf(s, "Speichern")).ToHaveCountAsync(0); await Expect(Knopf(s, "Löschen")).ToHaveCountAsync(0);
        foreach (var gesperrt in new[] { "/benutzer", "/kataloge" }) { await s.GotoAsync(server.Adresse + gesperrt); await Expect(s.Locator("main")).ToContainTextAsync("Berechtigung"); }
        await s.Context.CloseAsync();
    }

    [Fact]
    public async Task Kosten_NurMitRechtUndPreisAnlegen()
    {
        var pw = await Konto("ohnekosten", "Planung");
        var s = await server.Anmelden("de", "ohnekosten", pw);
        await s.GotoAsync(server.Adresse + "/projekt/1/kosten"); await Expect(s.Locator("main")).ToContainTextAsync("Berechtigung");
        await Expect(s.Locator("a[href='/projekt/1/kosten']")).ToHaveCountAsync(0);
        await s.GotoAsync(server.Adresse + "/preise"); await Expect(s.Locator("main")).ToContainTextAsync("Berechtigung");
        foreach (var a in new[] { "ausgabe/1/kosten.pdf", "ausgabe/1/kosten.xlsx", "ausgabe/1/lv.xlsx", "ausgabe/1/liste.xlsx?liste=Preisposition", "ausschreibung/1/1/82", "ausschreibung/1/1/83" })
        {
            var r = await s.APIRequest.GetAsync($"{server.Adresse}/{a}", new() { MaxRedirects = 0 });
            Assert.True(r.Status is 302 or 303 or 403, $"{a}: {r.Status}"); Assert.DoesNotContain("attachment", r.Headers.GetValueOrDefault("content-disposition") ?? "");
        }
        await s.Context.CloseAsync();

        s = await server.Anmelden();
        await Oeffnen(s, server.Adresse + "/projekt/1/kosten");
        await s.Locator(".kostenbaum .ast").First.ClickAsync(); await Expect(s.Locator(".kostenbaum .ast[aria-expanded=true]")).ToHaveCountAsync(1);
        var vorher = await s.Locator(".kostenbaum tfoot strong").InnerTextAsync();
        await Oeffnen(s, server.Adresse + "/projekt/1/kosten?reiter=fehlend");
        var zeilen = await s.Locator("[role=tabpanel] table").First.Locator("tbody tr").CountAsync();
        await s.Locator("button", new() { HasText = "Preis anlegen" }).First.ClickAsync();
        var dialog = s.Locator("dialog"); await dialog.GetByLabel("Kostengruppe").SelectOptionAsync("410"); await dialog.GetByLabel("Einheitspreis").FillAsync("100"); await s.Keyboard.PressAsync("Tab");
        await dialog.Locator(".haupt").ClickAsync(); await Expect(dialog).ToHaveCountAsync(0);
        await Expect(s.Locator("[role=tabpanel] table").First.Locator("tbody tr")).ToHaveCountAsync(zeilen - 1);
        await Oeffnen(s, server.Adresse + "/projekt/1/kosten"); await Expect(s.Locator(".kostenbaum tfoot strong")).Not.ToHaveTextAsync(vorher);

        // Prozentsätze gehören zum Projekt und wirken sofort auf Berechnung und Rahmen
        async Task Prozente(string mwst, string anpassung, string unvorhergesehen)
        {
            await s.Locator("button", new() { HasText = "Prozentsätze ändern" }).ClickAsync();
            foreach (var (feld, wert) in new[] { ("Mehrwertsteuer", mwst), ("Preisanpassung", anpassung), ("Unvorhergesehenes", unvorhergesehen) }) { await dialog.GetByLabel(feld).FillAsync(wert); await s.Keyboard.PressAsync("Tab"); }
            await dialog.Locator(".haupt").ClickAsync();
        }
        var summe = s.Locator("[role=tabpanel]"); await Expect(summe).ToContainTextAsync("Mehrwertsteuer 19 %"); await Expect(summe).ToContainTextAsync("Unvorhergesehenes 5 %");
        await Prozente("120", "2,5", "7"); await Expect(dialog.Locator(".fehler").First).ToBeVisibleAsync(); await dialog.GetByRole(AriaRole.Button, new() { Name = "Abbrechen" }).ClickAsync(); await Expect(summe).ToContainTextAsync("Mehrwertsteuer 19 %");
        await Prozente("7", "2,5", "10"); await Expect(dialog).ToHaveCountAsync(0);
        foreach (var t in new[] { "Mehrwertsteuer 7 %", "Preisanpassung 2,5 %", "Unvorhergesehenes 10 %" }) await Expect(summe).ToContainTextAsync(t);
        await Oeffnen(s, server.Adresse + "/projekt/1/kosten?reiter=rahmen"); await Expect(summe).ToContainTextAsync("Mehrwertsteuer 7 %");
        await Prozente("19", "", "5"); await Expect(summe).ToContainTextAsync("Mehrwertsteuer 19 %"); // Ausgangsstand für die übrigen Tests
        await s.Context.CloseAsync();

        // Ändern dürfen nur Administratoren, auch nicht die Verwaltung des Projekts
        foreach (var (name, rolle) in new[] { ("mitkosten", "Planung+Kosten"), ("projektleitung", "Verwaltung") })
        {
            pw = await Konto(name, rolle); s = await server.Anmelden("de", name, pw); await Oeffnen(s, server.Adresse + "/projekt/1/kosten");
            await Expect(s.Locator("[role=tabpanel]")).ToContainTextAsync("Mehrwertsteuer 19 %"); await Expect(s.Locator("button", new() { HasText = "Prozentsätze ändern" })).ToHaveCountAsync(0);
            await s.GotoAsync(server.Adresse + "/projekt/1"); foreach (var f in new[] { "Mehrwertsteuer", "Preisanpassung", "Unvorhergesehenes" }) await Expect(s.GetByLabel(f)).Not.ToBeEditableAsync();
            if (rolle == "Verwaltung") await Expect(s.GetByLabel("Bauherr")).ToBeEditableAsync();
            await s.Context.CloseAsync();
        }
    }

    [Fact]
    public async Task Bauleitung_PrueftMeldetMangelMitFotoUndNimmtAb()
    {
        var pw = await Konto("bauleiter", "Bauleitung");
        var s = await server.Anmelden("de", "bauleiter", pw, breite: 820, hoehe: 1180); // Tablet
        await Oeffnen(s, server.Adresse + Raum + "7?reiter=abnahme&gewerk=Trockenbau");
        await Expect(Knopf(s, "Abnehmen")).ToBeVisibleAsync();
        var punkte = s.Locator(".pruefpunkt"); var n = await punkte.CountAsync(); Assert.True(n >= 3);
        for (var i = 0; i < n; i++) { await punkte.Nth(i).Locator("button.inordnung").ClickAsync(); await Expect(punkte.Nth(i).Locator("button.inordnung")).ToHaveAttributeAsync("aria-pressed", "true"); }
        await punkte.Nth(0).Locator("button.nichtinordnung").ClickAsync(); await Knopf(s, "Mangel aufnehmen").ClickAsync();
        await s.Locator("dialog").GetByLabel("Wesentlich").CheckAsync(); await s.Locator("dialog").GetByLabel("Firma").FillAsync("Muster-Ausbau"); await s.Keyboard.PressAsync("Tab");
        await s.Locator("dialog .haupt").ClickAsync(); await Expect(s.Locator(".mangel")).ToHaveCountAsync(1);
        await s.Locator(".mangel input[type=file]").SetInputFilesAsync(new FilePayload { Name = "foto.png", MimeType = "image/png", Buffer = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==") });
        await Expect(s.Locator(".mangel img")).ToHaveCountAsync(1);
        async Task Abnehmen() { await Knopf(s, "Abnehmen").First.ClickAsync(); await s.Locator("dialog .haupt").ClickAsync(); }
        await Abnehmen(); await Expect(s.Locator("dialog")).ToContainTextAsync("wesentliche Mängel"); await s.Locator("dialog").GetByText("Abbrechen").ClickAsync();
        await Knopf(s, "Geprüft, erledigt").ClickAsync(); await Expect(s.Locator(".mangel")).ToContainTextAsync("geprüft und erledigt");
        await Abnehmen(); await Expect(s.Locator("dialog")).ToHaveCountAsync(0); await Expect(Knopf(s, "Abnahme zurücknehmen")).ToBeVisibleAsync();
        await Expect(punkte.Nth(1).Locator("button.entfaellt")).ToBeDisabledAsync();
        await Oeffnen(s, server.Adresse + Raum + "7?reiter=architektur"); await Expect(s.GetByLabel("Bodenfarbe")).Not.ToBeEditableAsync();
        await s.Context.CloseAsync();
    }

    [Fact]
    public async Task Entwicklung_StandFesthaltenVergleichenUndAusgeben()
    {
        var s = await server.Anmelden(); await Oeffnen(s, server.Adresse + "/projekt/1/entwicklung");
        await Expect(s.Locator(".linienbild .punkt").First).ToBeVisibleAsync();
        await Knopf(s, "Stand festhalten …").ClickAsync(); await s.Locator("#sn").FillAsync("Teststand"); await s.Locator("dialog .haupt").ClickAsync();
        await Expect(s.Locator("main")).ToContainTextAsync("Teststand");
        await s.Locator("#von").SelectOptionAsync(new SelectOptionValue { Label = (await s.Locator("#von option", new() { HasText = "Entwurf (" }).First.TextContentAsync())! });
        await Expect(s.Locator("td", new() { HasText = "338 Sonnenschutz" })).ToBeVisibleAsync(); // seit dem Entwurf dazugekommen
        foreach (var art in new[] { "entwicklung.xlsx", "aenderungen.xlsx", "termine.xlsx", "lv.xlsx" }) Assert.Equal(200, (await s.APIRequest.GetAsync($"{server.Adresse}/ausgabe/1/{art}")).Status);
        await s.GetByRole(AriaRole.Tab, new() { Name = "Änderungen" }).ClickAsync(); await Expect(s.Locator("tbody tr").First).ToBeVisibleAsync();
        await s.Context.CloseAsync();
    }

    [Fact]
    public async Task FachplanerHls_AendertNurSeinenBereich()
    {
        var pw = await Konto("hls", "Planung", "Architektur", "ELT/IT", "Labor/Ausstattung");
        var s = await server.Anmelden("de", "hls", pw);
        await Oeffnen(s, server.Adresse + Raum + "4?reiter=architektur");
        await Expect(s.GetByLabel("Bodenfarbe")).Not.ToBeEditableAsync();
        await s.GetByRole(AriaRole.Tab, new() { Name = "HLS" }).ClickAsync();
        // Lüftung: Umschalten übernimmt den berechneten Wert, danach folgt der Luftwechsel der Zuluft
        await s.GetByLabel("Vorgabe durch").SelectOptionAsync(new SelectOptionValue { Label = "Volumenstrom" });
        await Expect(s.GetByLabel("Zuluft [m³/h]")).ToHaveValueAsync("100,8");
        await s.GetByLabel("Zuluft [m³/h]").FillAsync("151,2"); await s.Keyboard.PressAsync("Tab");
        await Expect(s.Locator("output")).ToHaveTextAsync("3,00");
        await s.GetByLabel("Temperatur Winter").FillAsync("warm"); await s.Keyboard.PressAsync("Tab");
        await Expect(s.Locator(".fehler")).ToContainTextAsync("Zahl");
        await s.GetByLabel("Temperatur Winter").FillAsync("21.5"); await s.Keyboard.PressAsync("Tab");
        await Knopf(s, "Speichern").ClickAsync();
        await Expect(s.Locator(".hs-aktionen .meldung")).ToContainTextAsync("Gespeichert");
        await s.ReloadAsync();
        await Expect(s.GetByLabel("Temperatur Winter")).ToHaveValueAsync("21,5");
        await s.Context.CloseAsync();
    }

    [Fact]
    public async Task NurTastatur_ReiterUndRaumteil()
    {
        var s = await server.Anmelden();
        await Oeffnen(s, server.Adresse + Raum + "6?reiter=uebersicht");
        await s.GetByRole(AriaRole.Tab, new() { Name = "Übersicht" }).FocusAsync();
        for (var i = 0; i < 3; i++) await s.Keyboard.PressAsync("ArrowRight"); // über „3D“ und „Architektur“
        await Expect(s.GetByRole(AriaRole.Tab, new() { Name = "Wände" })).ToBeFocusedAsync();
        await s.GetByRole(AriaRole.Button, new() { Name = "+ Wand" }).FocusAsync(); await s.Keyboard.PressAsync("Enter");
        await Expect(s.Locator("dialog input").First).ToBeFocusedAsync();
        await s.Keyboard.TypeAsync("Z"); await s.Keyboard.PressAsync("Enter"); // Enter speichert
        await Expect(s.Locator("dialog")).ToHaveCountAsync(0);
        await Expect(s.Locator("td", new() { HasTextRegex = new Regex("^Z$") })).ToBeVisibleAsync();
        await s.GetByRole(AriaRole.Button, new() { Name = "Löschen: Z" }).FocusAsync(); await s.Keyboard.PressAsync("Enter");
        await Expect(s.Locator("dialog")).ToContainTextAsync("rückgängig");
        await s.Keyboard.PressAsync("Escape");
        await Expect(s.Locator("dialog")).ToHaveCountAsync(0);
        await s.GetByRole(AriaRole.Button, new() { Name = "Löschen: Z" }).ClickAsync(); await Knopf(s, "Endgültig löschen").ClickAsync();
        await Expect(s.Locator("td", new() { HasTextRegex = new Regex("^Z$") })).ToHaveCountAsync(0);
        await s.Context.CloseAsync();
    }

    [Fact]
    public async Task Ungespeichertes_WarntBeimVerlassen_NichtBeimReiterwechsel()
    {
        var s = await server.Anmelden();
        await Oeffnen(s, server.Adresse + Raum + "7?reiter=architektur");
        await s.GetByLabel("Bodenfarbe").FillAsync("RAL 9999"); await s.Keyboard.PressAsync("Tab");
        await s.GetByRole(AriaRole.Tab, new() { Name = "HLS" }).ClickAsync(); await s.GetByRole(AriaRole.Tab, new() { Name = "Architektur" }).ClickAsync();
        await Expect(s.GetByLabel("Bodenfarbe")).ToHaveValueAsync("RAL 9999");
        await s.GetByRole(AriaRole.Link, new() { Name = "0.1.1 Flur" }).ClickAsync();
        await Expect(s.Locator("dialog")).ToContainTextAsync("Ungespeicherte");
        await s.Locator("dialog").GetByText("Verwerfen").ClickAsync();
        await Expect(s.Locator("h1")).ToContainTextAsync("Flur");
        await s.Context.CloseAsync();
    }

    [Fact]
    public async Task Fachliste_FilternSammeländernUndAusgeben()
    {
        var s = await server.Anmelden();
        await s.GotoAsync(server.Adresse + "/projekt/1/listen/Fenster");
        await s.GetByLabel("Filter für Raumnummer").FillAsync("0.1.8"); await s.Keyboard.PressAsync("Tab");
        await Expect(s.Locator(".hs-aktionen .meldung")).ToContainTextAsync("2 Einträge");
        await s.GetByLabel("Alle auswählen").CheckAsync(); await Knopf(s, "Sammeländerung").ClickAsync();
        await s.Locator("#sf").SelectOptionAsync("Glastyp"); await s.Locator("dialog input[type=text]").FillAsync("Prüfglas"); await s.Keyboard.PressAsync("Tab");
        await Expect(s.Locator("dialog")).ToContainTextAsync("ändern sich 2");
        await Knopf(s, "Ändern").ClickAsync();
        await Expect(s.Locator(".hs-aktionen .meldung")).ToContainTextAsync("2 Datensätze geändert");
        var laden = s.WaitForDownloadAsync(); await s.GetByRole(AriaRole.Link, new() { Name = "CSV" }).ClickAsync();
        var csv = await File.ReadAllTextAsync((await (await laden).PathAsync())!);
        Assert.Equal(3, csv.Trim().Split("\r\n").Length); Assert.Contains("0.1.8", csv);
        await s.Context.CloseAsync();
    }

    [Fact]
    public async Task Import_VorlageHerunterladenAendernEinlesen()
    {
        var s = await server.Anmelden();
        await s.GotoAsync(server.Adresse + "/projekt/1/import");
        var laden = s.WaitForDownloadAsync(); await s.GetByRole(AriaRole.Link, new() { Name = "Vorlage mit Daten" }).ClickAsync();
        var datei = Path.Combine(Path.GetTempPath(), $"hsrb-{Guid.NewGuid():N}.xlsx"); await (await laden).SaveAsAsync(datei);
        using (var wb = new ClosedXML.Excel.XLWorkbook(datei))
        {
            var w = wb.Worksheets.Single(x => x.Cell(1, 1).GetString() == "#Raum");
            w.Cell(w.Column(w.Row(1).CellsUsed().Single(c => c.GetString() == "Nummer").Address.ColumnNumber).CellsUsed().Single(c => c.GetString() == "0.1.9").Address.RowNumber, w.Row(1).CellsUsed().Single(c => c.GetString() == "Bezeichnung").Address.ColumnNumber).SetValue("Umbenannt");
            wb.Save();
        }
        await Server.DateiWaehlen(s, datei);
        await Expect(s.Locator("main")).ToContainTextAsync("0 neu · 1 geändert", new() { Timeout = 20000 });
        await Knopf(s, "Übernehmen").ClickAsync();
        await Expect(s.Locator(".hs-aktionen .meldung")).ToContainTextAsync("1 Datensätze übernommen");
        File.Delete(datei);
        await s.Context.CloseAsync();
    }

    [Fact]
    public async Task Import_EigeneListeDxfPlanUndIfcModell()
    {
        var s = await server.Anmelden(); var ordner = Directory.CreateTempSubdirectory("hsrb-ein-").FullName;
        async Task Pruefen(string zahlen) { await Knopf(s, "Vorschau erstellen").ClickAsync(); await Expect(s.Locator("main")).ToContainTextAsync(zahlen, new() { Timeout = 20000 }); }

        await s.GotoAsync(server.Adresse + "/projekt/1/import"); await s.GetByRole(AriaRole.Tab, new() { Name = "Eigene Liste (Excel, CSV)" }).ClickAsync(); await Expect(s.Locator("main")).ToContainTextAsync("aus beliebigen Tabellen");
        var csv = Path.Combine(ordner, "liste.csv"); await File.WriteAllTextAsync(csv, "Raum-Nr.;Raumname;Größe m2;Farbe\nL-901;Listenraum;12,5;rot\n;Summe;12,5;\n");
        await Server.DateiWaehlen(s, csv);
        await Expect(s.GetByLabel("Feld im Raumbuch: Raum-Nr.")).ToHaveValueAsync("Nummer"); await Expect(s.GetByLabel("Feld im Raumbuch: Farbe")).ToHaveValueAsync("");
        await Pruefen("1 neu · 0 geändert · 0 unverändert · 1 Fehler"); await Expect(Knopf(s, "Übernehmen")).ToBeDisabledAsync();
        await Bild(s, "import-liste"); await s.GetByLabel("1 fehlerhafte Zeilen auslassen").CheckAsync(); await Knopf(s, "Übernehmen").ClickAsync();
        await Expect(s.Locator(".hs-aktionen .meldung")).ToContainTextAsync("1 Datensätze übernommen");

        await s.GetByRole(AriaRole.Tab, new() { Name = "CAD-Plan (DXF)" }).ClickAsync(); await Expect(s.Locator("main")).ToContainTextAsync("geschlossenen Polylinien");
        var dxf = Path.Combine(ordner, "plan.dxf"); await File.WriteAllTextAsync(dxf, "0\nSECTION\n2\nENTITIES\n0\nLWPOLYLINE\n8\nRAUM\n90\n6\n70\n1\n10\n0\n20\n0\n10\n5\n20\n0\n10\n5\n20\n2.5\n10\n3\n20\n2.5\n10\n3\n20\n4\n10\n0\n20\n4\n42\n0.3\n0\nTEXT\n8\nTXT\n10\n1\n20\n1\n1\nD-901\n0\nTEXT\n8\nTXT\n10\n1\n20\n0.5\n1\nPlanraum\n0\nENDSEC\n0\nEOF\n");
        await Server.DateiWaehlen(s, dxf); await Expect(s.Locator("#einheit")).ToHaveValueAsync("1000");
        await s.Locator("#hoehe").FillAsync("3000"); await s.Keyboard.PressAsync("Tab"); await s.GetByLabel("Wände aus dem Umriss anlegen (Räume ohne Wände)").CheckAsync(); await Pruefen("7 neu · 0 geändert"); await Bild(s, "import-dxf");
        await Knopf(s, "Übernehmen").ClickAsync(); await Expect(s.Locator(".hs-aktionen .meldung")).ToContainTextAsync("7 Datensätze übernommen");
        // Der Umriss aus dem Plan bestimmt die 3D-Ansicht
        var drei = await s.Context.NewPageAsync(); await drei.GotoAsync(server.Adresse + "/projekt/1"); await drei.GetByLabel("Raum suchen").FillAsync("D-901"); await drei.GetByRole(AriaRole.Link, new() { Name = "D-901" }).First.ClickAsync();
        await drei.Locator("#reiter-3d").ClickAsync(); await Expect(drei.Locator(".raum3d canvas")).ToBeVisibleAsync(); await Expect(drei.Locator("[role=tabpanel]")).ToContainTextAsync("Form aus dem importierten Umriss"); await Expect(drei.Locator(".raum3d-hinweise")).ToHaveCountAsync(0);
        await drei.WaitForTimeoutAsync(400); await Bild(drei, "3d-umriss"); await Knopf(drei, "Von oben").ClickAsync(); await drei.WaitForTimeoutAsync(300); await Bild(drei, "3d-umriss-oben"); await drei.CloseAsync();

        await s.GetByRole(AriaRole.Tab, new() { Name = "Gebäudemodell (IFC)" }).ClickAsync(); await Expect(s.Locator("main")).ToContainTextAsync("aus einem Modell"); await Server.DateiWaehlen(s, dxf);
        await Expect(s.Locator(".hs-aktionen .meldung")).ToContainTextAsync("kein lesbares IFC-Modell");
        var ifc = Path.Combine(ordner, "m.ifc"); await File.WriteAllBytesAsync(ifc, await (await s.APIRequest.GetAsync(server.Adresse + "/ausgabe/1/projekt.ifc")).BodyAsync());
        await Server.DateiWaehlen(s, ifc); await Pruefen("0 neu ·"); await Expect(s.Locator("main")).ToContainTextAsync("0 Fehler"); await Bild(s, "import-ifc");
        Directory.Delete(ordner, true); await s.Context.CloseAsync();
    }

    [Fact]
    public async Task Anhang_BildHochladenUndAnzeigen()
    {
        var s = await server.Anmelden();
        await Oeffnen(s, server.Adresse + Raum + "8");
        var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");
        await s.SetInputFilesAsync("#datei", new FilePayload { Name = "Grundriss.png", MimeType = "image/png", Buffer = png });
        await Expect(s.Locator("img.bild")).ToBeVisibleAsync();
        Assert.Equal(1, await s.EvaluateAsync<int>("async () => { const i = document.querySelector('img.bild'); await i.decode(); return i.naturalWidth; }"));
        await s.SetInputFilesAsync("#datei", new FilePayload { Name = "böse.html", MimeType = "text/html", Buffer = "<script>alert(1)</script>"u8.ToArray() });
        var link = s.GetByRole(AriaRole.Link, new() { Name = "böse.html" }); await Expect(link).ToBeVisibleAsync();
        var antwort = await s.APIRequest.GetAsync(server.Adresse + await link.GetAttributeAsync("href"));
        Assert.Equal("application/octet-stream", antwort.Headers["content-type"]); Assert.StartsWith("attachment", antwort.Headers["content-disposition"]);
        // Als Bild ausgegeben, aber keines: wird nicht angezeigt und nur zum Herunterladen ausgeliefert
        await s.SetInputFilesAsync("#datei", new FilePayload { Name = "falsch.png", MimeType = "image/png", Buffer = "<script>alert(1)</script>"u8.ToArray() });
        link = s.GetByRole(AriaRole.Link, new() { Name = "falsch.png" }); await Expect(link).ToBeVisibleAsync(); await Expect(s.Locator("img.bild")).ToHaveCountAsync(1);
        antwort = await s.APIRequest.GetAsync(server.Adresse + await link.GetAttributeAsync("href") + "?bild=true");
        Assert.Equal("application/octet-stream", antwort.Headers["content-type"]); Assert.StartsWith("attachment", antwort.Headers["content-disposition"]);
        await s.Context.CloseAsync();
    }

    [Fact]
    public async Task Http_ZugriffSpracheUndKopfzeilen()
    {
        using var h = server.Http();
        foreach (var u in new[] { "/", "/projekt/1", "/benutzer", "/ausgabe/1/projekt.json", "/ausgabe/1/vorlage.xlsx", "/anhang/1" })
        {
            var r = await h.GetAsync(u); Assert.Equal(HttpStatusCode.Redirect, r.StatusCode); Assert.Contains("/anmelden", r.Headers.Location!.ToString());
        }
        h.DefaultRequestHeaders.AcceptLanguage.ParseAdd("fr-FR");
        var e = await h.GetAsync("/anmelden"); var t = await e.Content.ReadAsStringAsync();
        Assert.Contains("frame-ancestors 'none'", e.Headers.GetValues("Content-Security-Policy").Single());
        await h.GetAsync("/sprache?w=es&zurueck=/anmelden"); t = WebUtility.HtmlDecode(await h.GetStringAsync("/anmelden")); Assert.Contains("Iniciar sesión", t); Assert.Contains("<html lang=\"es\"", t);
        foreach (var ziel in new[] { "https://example.org", "//example.org", "/\\example.org" })
        {
            var r = await h.GetAsync("/sprache?w=de&zurueck=" + Uri.EscapeDataString(ziel)); Assert.Equal("/", r.Headers.Location!.ToString());
        }
        Assert.Contains("bereits abgeschlossen", await h.GetStringAsync("/einrichtung"));
    }

    [Fact]
    public async Task Anmeldung_SperrtNachFuenfFehlversuchen()
    {
        var pw = await Konto("sperre", "Lesen");
        using var h = server.Http(); await h.GetAsync("/sprache?w=de");
        async Task<(HttpStatusCode, string)> Versuch(string p)
        {
            var seite = await h.GetStringAsync("/anmelden");
            var token = Regex.Match(seite, "name=\"__RequestVerificationToken\" value=\"([^\"]+)\"").Groups[1].Value;
            var r = await h.PostAsync("/anmelden", new FormUrlEncodedContent(new Dictionary<string, string> { ["_handler"] = "anmelden", ["__RequestVerificationToken"] = token, ["E.Name"] = "sperre", ["E.Passwort"] = p }));
            return (r.StatusCode, await r.Content.ReadAsStringAsync());
        }
        for (var i = 0; i < 4; i++) Assert.Contains("ist falsch", (await Versuch("falsch")).Item2);
        Assert.Contains("gesperrt", (await Versuch("falsch")).Item2);
        Assert.Contains("gesperrt", (await Versuch(pw)).Item2);
        Assert.Equal(HttpStatusCode.BadRequest, (await h.PostAsync("/anmelden", new FormUrlEncodedContent([new("_handler", "anmelden")]))).StatusCode); // ohne Formularschutz
    }
}
