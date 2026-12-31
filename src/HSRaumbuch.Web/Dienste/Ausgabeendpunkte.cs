using System.Globalization;
using System.IO.Compression;
using System.Security.Claims;
using System.Text.Json;
using HubeSoft.Raumbuch.Ausgabe;
using HubeSoft.Raumbuch.Daten;
using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;
using Microsoft.AspNetCore.Localization;

namespace HubeSoft.Raumbuch.Web.Dienste;

public static class Ausgabeendpunkte
{
    private const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    /// <summary>Nur Bildformate ohne ausführbaren Inhalt werden im Browser angezeigt (kein SVG).</summary>
    public static readonly string[] Bilder = ["image/png", "image/jpeg", "image/webp", "image/gif"];

    public static string Adresse(int projekt, string art, string? liste = null, Listenauswahl? auswahl = null, IEnumerable<int>? raeume = null, string? bereich = null)
    {
        var q = new List<string>();
        if (liste is not null) q.Add("liste=" + liste);
        if (auswahl is not null) q.Add("auswahl=" + Uri.EscapeDataString(JsonSerializer.Serialize(auswahl)));
        if (raeume is not null) q.Add("raeume=" + string.Join(',', raeume));
        if (bereich is not null) q.Add("bereich=" + bereich);
        return $"/ausgabe/{projekt}/{art}{(q.Count > 0 ? "?" + string.Join('&', q) : "")}";
    }

    /// <summary>phase = 81, 82 oder 83.</summary>
    public static string Gaebadresse(int projekt, int ausschreibung, int phase, string fassung) => $"/ausschreibung/{projekt}/{ausschreibung}/{phase}?fassung={fassung}";

    /// <summary>Entpackter Inhalt eines abgelegten Modells.</summary>
    public static Stream Modelldatei(string pfad) => new GZipStream(File.OpenRead(pfad), CompressionMode.Decompress);

    private static string Dateiname(string name) => string.Concat(name.Select(z => Path.GetInvalidFileNameChars().Contains(z) ? '-' : z));

    public static void Zuordnen(WebApplication app)
    {
        app.MapGet("/handbuch", (string? sprache) => Results.Content(Handbuch.Seite(sprache is not null && Texte.Sprachen.Contains(sprache) ? sprache : Texte.Sprache), "text/html; charset=utf-8")).AllowAnonymous();
        // Öffentlicher Teil, den der Server ohnehin jedem Browser zeigt
        app.MapGet("/zertifikat", (Serverzertifikat z) => z.Aussteller is { } a ? Results.File(a.RawData, "application/x-x509-ca-cert", "HS-Raumbuch.cer") : Results.NotFound()).AllowAnonymous();
        app.MapGet("/sprache", (HttpContext c, string? w, string? zurueck) =>
        {
            if (Texte.Sprachen.Contains(w))
                c.Response.Cookies.Append(CookieRequestCultureProvider.DefaultCookieName, CookieRequestCultureProvider.MakeCookieValue(new(w!)), new() { Expires = DateTimeOffset.UtcNow.AddYears(1), SameSite = SameSiteMode.Lax, Secure = true, HttpOnly = true, IsEssential = true });
            return Results.LocalRedirect(Lokal(zurueck));
        }).AllowAnonymous();

        app.MapGet("/ausgabe/{projekt:int}/{art}", async (int projekt, string art, string? liste, string? auswahl, string? raeume, string? bereich, ClaimsPrincipal p, Raumbuchdienst dienst, Katalogspeicher katalog) =>
        {
            var n = Sitzung.Nutzer(p);
            int[]? nur = string.IsNullOrEmpty(raeume) ? null : [.. raeume.Split(',').Select(x => int.TryParse(x, out var i) ? i : 0).Take(5000)];
            Listenauswahl a;
            try { a = string.IsNullOrEmpty(auswahl) ? new() : JsonSerializer.Deserialize<Listenauswahl>(auswahl) ?? new(); } catch (JsonException) { return Results.BadRequest(); }
            try
            {
                var recht = await dienst.RechteAsync(n, projekt);
                var d = new Projektdaten(await dienst.ProjektAsync(n, projekt), await dienst.RaeumeAsync(n, projekt, nur), await dienst.TuerenAsync(n, projekt), await katalog.WerteAsync(), recht.Kosten);
                if (nur is not null) d = d with { Einheiten = [] };
                if (bereich is { Length: > 1 } && int.TryParse(bereich.AsSpan(1), out var bid))
                {
                    // „g12“ = Gebäude, „e7“ = Geschoss; gemeinsame Ausstattung hat kein Geschoss; Türen gehören dazu, wenn eine Seite im Bereich liegt
                    d = d with { Raeume = [.. d.Raeume.Where(r => (bereich[0] == 'g' ? r.GebaeudeId : r.GeschossId) == bid)], Einheiten = bereich[0] == 'g' ? [.. d.Einheiten.Where(e => e.GebaeudeId == bid)] : [] };
                    var ids = d.Raeume.Select(r => r.Id).ToHashSet();
                    d = d with { Tueren = [.. d.Tueren.Where(t => bereich[0] == 'g' ? t.GebaeudeId == bid : t.Seiten.Any(s => ids.Contains(s.Wand?.RaumId ?? 0)))] };
                }
                var l = Liste.Von(liste ?? "Raum");
                if ((l.Kostenliste && art.StartsWith("liste.", StringComparison.OrdinalIgnoreCase) || art.StartsWith("kosten.", StringComparison.OrdinalIgnoreCase) || art.StartsWith("lv.", StringComparison.OrdinalIgnoreCase)) && !recht.Kosten) return Results.Forbid();
                var mf = new Mangelfilter(a.Filter.GetValueOrDefault("Gebaeude"), a.Filter.GetValueOrDefault("Gewerk"), a.Filter.GetValueOrDefault("Firma"), a.Filter.GetValueOrDefault("Status"), a.Filter.GetValueOrDefault("Raum"));
                async Task<List<Auswertung>> Wartung()
                {
                    var f = new Fristfilter(a.Filter.GetValueOrDefault("Gebaeude"), a.Filter.GetValueOrDefault("Art"), a.Filter.GetValueOrDefault("Firma"), a.Filter.GetValueOrDefault("Stufe"));
                    return [Fristen.Auswertung(Fristen.Von(await dienst.FristbauteileAsync(n, projekt), DateOnly.FromDateTime(DateTime.Today), d.Werte).Where(f.Passt))];
                }
                async Task<List<Auswertung>> Staende()
                {
                    int? Id(string s) => int.TryParse(a.Filter.GetValueOrDefault(s), out var i) && i > 0 ? i : null;
                    var (x, y) = (await dienst.StandAsync(n, projekt, Id("Von")), await dienst.StandAsync(n, projekt, Id("Bis")));
                    var (da, db) = (Standdaten.Entpacken(x.Inhalt!.Daten), Standdaten.Entpacken(y.Inhalt!.Daten));
                    string Name(Projektstand s) => s.Id == 0 ? Texte.T("U_AktuellerStand") : $"{s.Name ?? Texte.T("U_Automatisch")} ({s.ZeitUtc.ToLocalTime():d})";
                    var l = new List<Auswertung> { new(Texte.T("U_Uebersicht"), [Texte.T("U_Kennwert"), Name(x), Name(y), Texte.T("A_Differenz")], [[Texte.T("Typen_Raum"), x.Raeume, y.Raeume, y.Raeume - x.Raeume], [Texte.T("F_Flaeche") + " [m²]", x.Flaeche, y.Flaeche, y.Flaeche - x.Flaeche]]) };
                    if (recht.Kosten)
                    {
                        foreach (var (t, p, q) in new[] { ("A_Einzelkosten", x.Einzelkosten, y.Einzelkosten), ("A_Netto", x.Netto, y.Netto), ("A_Brutto", x.Brutto, y.Brutto) }) l[0].Zeilen.Add([Texte.T(t) + " [€]", p, q, q - p]);
                        l.AddRange(Enum.GetValues<Standsicht>().Select(s => Entwicklung.Tabelle(Texte.Wert(s), Entwicklung.Kosten(da, db, s, d.Werte), false, Texte.Wert(s), Name(x), Name(y), false)));
                    }
                    l.Add(Entwicklung.Tabelle(Texte.T("U_MengenVergleich"), Entwicklung.Mengen(da, db, false, d.Werte), false, Texte.T("A_Bauteil"), Name(x), Name(y), true));
                    l.Add(Entwicklung.Tabelle($"{Texte.T("U_MengenVergleich")} ({Texte.T("U_JeRaum")})", Entwicklung.Mengen(da, db, true, d.Werte), true, Texte.T("A_Bauteil"), Name(x), Name(y), true));
                    return l;
                }
                async Task<List<Auswertung>> Aenderungen()
                {
                    string? wer = a.Filter.GetValueOrDefault("Wer"), was = a.Filter.GetValueOrDefault("Art"); var namen = d.Raeume.ToDictionary(r => r.Id, r => $"{r.Nummer} {r.Bezeichnung}");
                    var l = await dienst.ProtokollAsync(n, projekt, null, 100000, Kurz.Tag(a.Filter.GetValueOrDefault("Von")), Kurz.Tag(a.Filter.GetValueOrDefault("Bis")));
                    return [new(Texte.T("U_Aenderungen"), [Texte.T("U_Zeit"), Texte.T("U_Wer"), Texte.T("Typ_Raum"), Texte.T("A_Element"), Texte.T("F_Bezeichnung"), Texte.T("U_Aktion"), Texte.T("A_Merkmal"), Texte.T("U_Vorher"), Texte.T("U_Nachher")],
                        [.. l.Where(p => (string.IsNullOrEmpty(wer) || p.Benutzer == wer) && (string.IsNullOrEmpty(was) || p.Art == was)).Select(p =>
                        {
                            var typ = typeof(Raum).Assembly.GetType("HubeSoft.Raumbuch.Modell." + p.Art); var f = Eigenmerkmale.Finden(d.Projekt.Merkmale, typ, p.Feld);
                            return new object?[] { p.ZeitUtc.ToLocalTime().ToString("g"), p.Benutzer, p.RaumId is { } r ? namen.GetValueOrDefault(r) ?? Texte.T("U_GeloeschterRaum") : null, Texte.T("Typ_" + p.Art), p.Titel, Texte.Wert(p.Aktion), p.Feld is null ? null : Eigenmerkmale.Titel(d.Projekt.Merkmale, typ ?? typeof(Raum), p.Feld), Bausteine.Verlauf.Wert(d.Werte, f, p.Alt), Bausteine.Verlauf.Wert(d.Werte, f, p.Neu) };
                        })])];
                }
                (byte[] Inhalt, string Typ, string Name)? e = art.ToLowerInvariant() switch
                {
                    "liste.xlsx" => (Excel.Liste(d, l, a), Xlsx, l.Titel),
                    "liste.pdf" => (Pdf.Liste(d, l, a), "application/pdf", l.Titel),
                    "liste.csv" => (Textausgabe.Csv(d, l, a), "text/csv; charset=utf-8", l.Titel),
                    "raumblatt.pdf" => (Pdf.Raumblatt(d), "application/pdf", d.Raeume.Count == 1 ? $"{Texte.T("A_Raumblatt")} {d.Raeume[0].Nummer}" : Texte.T("A_Raumblatt")),
                    "raumblatt.docx" => (Word.Raumblatt(d), "application/vnd.openxmlformats-officedocument.wordprocessingml.document", d.Raeume.Count == 1 ? $"{Texte.T("A_Raumblatt")} {d.Raeume[0].Nummer}" : Texte.T("A_Raumblatt")),
                    "massen.pdf" => (Pdf.Auswertungen(d, Texte.T("A_Massen"), Massenauszug.Von(d)), "application/pdf", Texte.T("A_Massen")),
                    "massen.xlsx" => (Excel.Auswertungen(d, Massenauszug.Von(d)), Xlsx, Texte.T("A_Massen")),
                    "bedarf.pdf" => (Pdf.Auswertungen(d, Texte.T("U_Bedarf"), Bedarfsrechnung.Auswertungen(d.Projekt)), "application/pdf", Texte.T("U_Bedarf")),
                    "bedarf.xlsx" => (Excel.Auswertungen(d, Bedarfsrechnung.Auswertungen(d.Projekt)), Xlsx, Texte.T("U_Bedarf")),
                    "wartung.pdf" => (Pdf.Auswertungen(d, Texte.T("Typen_Wartung"), await Wartung(), quer: true), "application/pdf", Texte.T("Typen_Wartung")),
                    "wartung.xlsx" => (Excel.Auswertungen(d, await Wartung()), Xlsx, Texte.T("Typen_Wartung")),
                    "kosten.pdf" => (Pdf.Auswertungen(d, Texte.T("U_Kosten"), Kostenrechnung.Auswertungen(d, false)), "application/pdf", Texte.T("U_Kosten")),
                    "kosten.xlsx" => (Excel.Auswertungen(d, Kostenrechnung.Auswertungen(d, true)), Xlsx, Texte.T("U_Kosten")),
                    "lv.xlsx" => (Excel.Leistungsverzeichnis(d, Leistungsverzeichnis.Von(Kostenrechnung.Berechnen(d), d.Werte)), Xlsx, Texte.T("A_Lv")),
                    "entwicklung.xlsx" => (Excel.Auswertungen(d, await Staende()), Xlsx, Texte.T("U_Entwicklung")),
                    "aenderungen.xlsx" => (Excel.Auswertungen(d, await Aenderungen()), Xlsx, Texte.T("U_Aenderungen")),
                    "termine.xlsx" => (Excel.Auswertungen(d, Baustelle.Terminliste(d, DateOnly.FromDateTime(DateTime.Today))), Xlsx, Texte.T("U_Termine")),
                    "abnahme.pdf" => (Pdf.Abnahme(d, mf.Gewerk), "application/pdf", Texte.T("A_Abnahmeprotokoll")),
                    "checkliste.pdf" => (Pdf.Abnahme(d, mf.Gewerk, leer: true), "application/pdf", Texte.T("A_Checkliste")),
                    "maengel.pdf" => (Pdf.Maengel(d, mf, await dienst.MangelfotosAsync(n, projekt, [.. Baustelle.Maengel(d, mf).Select(x => x.Mangel.Id)])), "application/pdf", Texte.T("Typen_Mangel")),
                    "maengel.xlsx" => (Excel.Auswertungen(d, [Baustelle.Maengelliste(d, mf)]), Xlsx, Texte.T("Typen_Mangel")),
                    "bauablauf.xlsx" => (Excel.Auswertungen(d, [Baustelle.Uebersicht(d)]), Xlsx, Texte.T("U_Bauablauf")),
                    "sicherheit.pdf" => (Pdf.Sicherheit(d), "application/pdf", Texte.T("A_Sicherheit")),
                    "merkmale.xlsx" => (Excel.Merkmalliste(d), Xlsx, Texte.T("A_Merkmalliste")),
                    "vorlage.xlsx" => (Excel.Vorlage(d, false), Xlsx, Texte.T("U_Vorlage")),
                    "vorlage-leer.xlsx" => (Excel.Vorlage(d, true), Xlsx, Texte.T("U_VorlageLeer")),
                    "projekt.json" => (Textausgabe.Json(d), "application/json", "Projekt"),
                    "projekt.ifc" => (Ifc.Schreiben(d), "application/x-step", "IFC4"),
                    _ => null
                };
                if (e is not { } x) return Results.NotFound();
                var name = $"{d.Projekt.Nummer ?? d.Projekt.Name} {x.Name} {DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}{Path.GetExtension(art)}";
                return Results.File(x.Inhalt, x.Typ, Dateiname(name));
            }
            catch (KeinZugriffException) { return Results.Forbid(); }
            catch (NichtGefundenException) { return Results.NotFound(); }
        }).RequireAuthorization();

        app.MapGet("/ausschreibung/{projekt:int}/{id:int}/{phase:int}", async (int projekt, int id, int phase, string? fassung, ClaimsPrincipal p, Raumbuchdienst dienst) =>
        {
            fassung ??= Gaeb.Fassungen[0];
            if (!Enum.IsDefined((Gaebphase)phase) || !Gaeb.Fassungen.Contains(fassung)) return Results.NotFound();
            try
            {
                var n = Sitzung.Nutzer(p); var (a, gruppen) = await dienst.AusschreibungAsync(n, projekt, id); var pr = await dienst.ProjektAsync(n, projekt);
                return Results.File(Gaeb.Schreiben(pr, a, gruppen, (Gaebphase)phase, fassung, typeof(Ausgabeendpunkte).Assembly.GetName().Version!.ToString(3)), "application/octet-stream", Dateiname($"{pr.Nummer ?? pr.Name} {a.Name}.x{phase}"));
            }
            catch (KeinZugriffException) { return Results.Forbid(); }
            catch (NichtGefundenException) { return Results.NotFound(); }
        }).RequireAuthorization();

        // Schon gepackt gespeichert und so gesendet; der Browser entpackt selbst
        app.MapGet("/modell/{id:int}", async (int id, HttpContext c, ClaimsPrincipal p, Raumbuchdienst dienst) =>
        {
            try
            {
                var (m, pfad) = await dienst.ModellAsync(Sitzung.Nutzer(p), id);
                c.Response.Headers.ContentEncoding = "gzip"; c.Response.Headers.CacheControl = "private, no-cache";
                return Results.File(pfad, "application/octet-stream", entityTag: new($"\"{m.Kennung}\""));
            }
            catch (KeinZugriffException) { return Results.Forbid(); }
            catch (NichtGefundenException) { return Results.NotFound(); }
        }).RequireAuthorization();

        // Kopie des Modells mit den Raumdaten; die abgelegte Datei bleibt, wie sie ist
        app.MapGet("/modell/{id:int}/raumdaten", async (int id, HttpContext c, ClaimsPrincipal p, Raumbuchdienst dienst, Katalogspeicher katalog) =>
        {
            try
            {
                var n = Sitzung.Nutzer(p); var (m, pfad) = await dienst.ModellAsync(n, id);
                var d = new Projektdaten(await dienst.ProjektAsync(n, m.ProjektId), await dienst.RaeumeAsync(n, m.ProjektId), [], await katalog.WerteAsync());
                var schreiben = IfcAnreichern.Vorbereiten(() => Modelldatei(pfad), d); c.Response.Headers.CacheControl = "private, no-store";
                return Results.Stream(ziel => schreiben(ziel, c.RequestAborted), "application/x-step", Dateiname($"{Path.GetFileNameWithoutExtension(m.Dateiname)} {Texte.T("Typen_Raum")} {DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.ifc"));
            }
            catch (KeinZugriffException) { return Results.Forbid(); }
            catch (NichtGefundenException) { return Results.NotFound(); }
            catch (InvalidDataException ex) { return Results.Text(Texte.T(ex.Message), statusCode: StatusCodes.Status422UnprocessableEntity); }
        }).RequireAuthorization();

        app.MapGet("/anhang/{id:int}", async (int id, bool? bild, ClaimsPrincipal p, Raumbuchdienst dienst) =>
        {
            try
            {
                var a = await dienst.AnhangAsync(Sitzung.Nutzer(p), id);
                var daten = a.Inhalt?.Daten ?? [];
                // Am Inhalt erkannt, damit es auch für früher gespeicherte Anhänge gilt
                return bild == true && Bildformat.Erkennen(daten) is { } typ ? Results.File(daten, typ) : Results.File(daten, "application/octet-stream", a.Dateiname);
            }
            catch (KeinZugriffException) { return Results.Forbid(); }
            catch (NichtGefundenException) { return Results.NotFound(); }
        }).RequireAuthorization();
    }

    /// <summary>Nur Ziele auf diesem Server, damit ein Link nicht auf fremde Seiten umleiten kann.</summary>
    public static string Lokal(string? ziel) => ziel is { Length: > 0 } && ziel[0] == '/' && !ziel.StartsWith("//", StringComparison.Ordinal) && !ziel.Contains('\\') && !ziel.Any(char.IsControl) ? ziel : "/";
}
