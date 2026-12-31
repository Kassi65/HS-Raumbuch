using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace HubeSoft.Raumbuch.Tests;

/// <summary>Startet das echte Programm mit leerem Datenordner und Demoprojekt auf einem freien Port.</summary>
public sealed class Server : IAsyncLifetime
{
    private readonly string _ordner = Directory.CreateTempSubdirectory("hsrb-web-").FullName;
    private Process _p = null!; private IPlaywright? _pw; private IBrowser? _browser;
    public string Adresse { get; private set; } = "";
    public string Passwort { get; private set; } = "";
    /// <summary>Blazor meldet ein Dateifeld erst kurz nach dem Zeichnen an; eine frühere Auswahl ginge verloren.</summary>
    public static async Task DateiWaehlen(IPage s, string datei) { await DateifeldBereit(s); await s.SetInputFilesAsync("#xl", datei); }
    public static async Task DateiWaehlen(IPage s, FilePayload datei) { await DateifeldBereit(s); await s.SetInputFilesAsync("#xl", datei); }
    // Als Funktion übergeben: Einen bloßen Ausdruck müsste die Seite bei jeder Wiederholung mit eval auswerten, das sperrt die CSP
    private static Task DateifeldBereit(IPage s) => s.WaitForFunctionAsync("() => document.querySelector('#xl')?._blazorInputFileNextFileId !== undefined");
    /// <summary>HSRB_EXE prüft statt des Entwicklungsstands ein fertiges Paket.</summary>
    public string Exe { get; } = Environment.GetEnvironmentVariable("HSRB_EXE") is { Length: > 0 } fertig ? fertig : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "HSRaumbuch.Web", "bin", AppContext.BaseDirectory.Contains("Release") ? "Release" : "Debug", "net10.0", "HS-Raumbuch.exe"));

    public static int FreierPort() { using var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); return ((IPEndPoint)l.LocalEndpoint).Port; }

    public async Task InitializeAsync()
    {
        var port = FreierPort(); Adresse = $"https://localhost:{port}";
        var bereit = new TaskCompletionSource();
        _p = new() { StartInfo = new(Exe, [$"/port:{port}", $"/data:{_ordner}", "/demo", "/lang:en"]) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, StandardOutputEncoding = System.Text.Encoding.UTF8 } };
        _p.OutputDataReceived += (_, e) =>
        {
            if (Regex.Match(e.Data ?? "", "“demo”, new password: (\\S+)") is { Success: true } m) Passwort = m.Groups[1].Value;
            if (e.Data?.Contains("is running") == true) bereit.TrySetResult();
            // Protokollierte Fehler samt der Zeilen danach merken, auch wenn die Oberfläche sie überspielt
            if (e.Data is { } z && (Regex.IsMatch(z, "^(fail|crit):") || _rest > 0)) { _rest = z.StartsWith("fail") || z.StartsWith("crit") ? 8 : _rest - 1; _protokoll.Add(z); }
        };
        _p.ErrorDataReceived += (_, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) Fehler.Add(e.Data); };
        _p.Start(); _p.BeginOutputReadLine(); _p.BeginErrorReadLine();
        await bereit.Task.WaitAsync(TimeSpan.FromSeconds(60));
    }
    public List<string> Fehler { get; } = [];
    private readonly List<string> _protokoll = []; private int _rest;

    public HttpClient Http(bool folgen = false) => new(new HttpClientHandler { ServerCertificateCustomValidationCallback = (_, _, _, _) => true, AllowAutoRedirect = folgen, CookieContainer = new() }) { BaseAddress = new(Adresse) };

    private readonly SemaphoreSlim _sperre = new(1, 1);
    public async Task<IBrowser> Browser()
    {
        await _sperre.WaitAsync();
        try { _pw ??= await Playwright.CreateAsync(); return _browser ??= await _pw.Chromium.LaunchAsync(new() { Channel = "msedge", Headless = true }); }
        finally { _sperre.Release(); }
    }

    public async Task<IPage> Anmelden(string sprache = "de", string name = "demo", string? passwort = null, ColorScheme farben = ColorScheme.Light, int breite = 1440, int hoehe = 950, ForcedColors kontrast = ForcedColors.None)
    {
        var k = await (await Browser()).NewContextAsync(new() { IgnoreHTTPSErrors = true, Locale = sprache, ColorScheme = farben, ForcedColors = kontrast, ViewportSize = new() { Width = breite, Height = hoehe }, AcceptDownloads = true });
        await k.AddCookiesAsync([new() { Name = ".AspNetCore.Culture", Value = Uri.EscapeDataString($"c={sprache}|uic={sprache}"), Url = Adresse, Secure = true }]);
        k.SetDefaultTimeout(30000); // der erste Excel-Abruf braucht auf ausgelasteten Rechnern über zehn Sekunden
        var s = await k.NewPageAsync();
        // Je Rechner sind 30 Anmeldungen in der Minute erlaubt, schnelle Testläufe kommen darüber: dann das nächste Zeitfenster abwarten
        for (var versuch = 0; ; versuch++)
        {
            await s.GotoAsync(Adresse + "/anmelden");
            await s.FillAsync("#name", name); await s.FillAsync("#pw", passwort ?? Passwort);
            var antwort = await s.RunAndWaitForResponseAsync(() => s.ClickAsync("button.haupt"), a => a.Request.Method == "POST" && a.Url.Contains("/anmelden"));
            if (antwort.Status != 429 || versuch == 14) break;
            await Task.Delay(5000);
        }
        await s.WaitForSelectorAsync("h1[tabindex]");
        return s;
    }

    public async Task DisposeAsync()
    {
        if (_browser is not null) await _browser.CloseAsync();
        _pw?.Dispose();
        if (!_p.HasExited) { _p.Kill(true); await _p.WaitForExitAsync(); }
        try { Directory.Delete(_ordner, true); } catch (IOException) { /* Virenscanner hält die Datei kurz fest */ }
        if (_protokoll.Count > 0) throw new InvalidOperationException("Das Programm hat Fehler protokolliert:\n" + string.Join("\n", _protokoll));
    }
}

[CollectionDefinition("Server")] public sealed class ServerSammlung : ICollectionFixture<Server>;
