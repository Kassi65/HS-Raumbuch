using System.Diagnostics;
using System.Net;
using System.Text.RegularExpressions;

namespace HubeSoft.Raumbuch.Tests;

/// <summary>Ersteinrichtung und Befehlszeile, jeweils mit eigenem Datenordner.</summary>
public sealed class BetriebTests : IDisposable
{
    private readonly string _ordner = Directory.CreateTempSubdirectory("hsrb-betrieb-").FullName;
    private static readonly string Exe = new Server().Exe;
    public void Dispose() { try { Directory.Delete(_ordner, true); } catch (IOException) { } }

    private Process Starten(params string[] p) => Process.Start(new ProcessStartInfo(Exe, [.. p, $"/data:{_ordner}"]) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, StandardOutputEncoding = System.Text.Encoding.UTF8, StandardErrorEncoding = System.Text.Encoding.UTF8 })!;
    private async Task<(int Code, string Text)> Befehl(params string[] p)
    {
        using var x = Starten([.. p, "/lang:en"]); var aus = x.StandardOutput.ReadToEndAsync(); var err = x.StandardError.ReadToEndAsync();
        await x.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(40)); return (x.ExitCode, await aus + await err);
    }
    private async Task Laufend(Func<HttpClient, string, Task> tun, params string[] p)
    {
        var port = Server.FreierPort(); using var x = Starten([.. p, $"/port:{port}", "/lang:en"]);
        try
        {
            var ausgabe = ""; while (await x.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(40)) is { } z) { ausgabe += z + "\n"; if (z.Contains("is running")) break; }
            Assert.Contains("is running", ausgabe);
            using var h = new HttpClient(new HttpClientHandler { ServerCertificateCustomValidationCallback = (_, _, _, _) => true, AllowAutoRedirect = false, CookieContainer = new() }) { BaseAddress = new($"https://localhost:{port}") };
            h.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en");
            await tun(h, ausgabe);
        }
        finally { if (!x.HasExited) { x.Kill(true); await x.WaitForExitAsync(); } }
    }
    private static async Task<HttpResponseMessage> Senden(HttpClient h, string seite, Dictionary<string, string> felder)
    {
        var html = await h.GetStringAsync(seite);
        felder["__RequestVerificationToken"] = Regex.Match(html, "name=\"__RequestVerificationToken\" value=\"([^\"]+)\"").Groups[1].Value;
        return await h.PostAsync(seite, new FormUrlEncodedContent(felder));
    }
    private static Task<HttpResponseMessage> Anmelden(HttpClient h, string name, string pw) => Senden(h, "/anmelden", new() { ["_handler"] = "anmelden", ["E.Name"] = name, ["E.Passwort"] = pw });

    [Fact]
    public async Task Ersteinrichtung_EinmaligUndDanachZuruecksetzbar()
    {
        await Laufend(async (h, _) =>
        {
            var r = await h.GetAsync("/anmelden"); Assert.Equal("/einrichtung", r.Headers.Location!.ToString());
            Dictionary<string, string> E(string pw, string pw2, string name = "chefin") => new() { ["_handler"] = "einrichtung", ["E.Anzeige"] = "Chefin", ["E.Name"] = name, ["E.Passwort"] = pw, ["E.Wiederholung"] = pw2 };
            Assert.Equal(HttpStatusCode.OK, (await Senden(h, "/einrichtung", E("kurz", "kurz"))).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await Senden(h, "/einrichtung", E("langes-Passwort", "anderes-Passwort"))).StatusCode);
            Assert.Equal(HttpStatusCode.Redirect, (await Anlegen(h, E("langes-Passwort", "langes-Passwort"))).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await h.GetAsync("/")).StatusCode);
            Assert.Contains("already", await h.GetStringAsync("/einrichtung"));
        });
        var (code, text) = await Befehl("/reset-admin"); Assert.Equal(0, code);
        var neu = Regex.Match(text, "new password: (\\S+)").Groups[1].Value;
        await Laufend(async (h, _) =>
        {
            Assert.Equal(HttpStatusCode.OK, (await Anmelden(h, "chefin", "langes-Passwort")).StatusCode);
            Assert.Equal(HttpStatusCode.Redirect, (await Anmelden(h, "chefin", neu)).StatusCode);
        });
        Assert.Equal(1, (await Befehl("/reset-admin:gibtesnicht")).Code);
    }
    private static Task<HttpResponseMessage> Anlegen(HttpClient h, Dictionary<string, string> e) => Senden(h, "/einrichtung", e);

    [Fact]
    public async Task Sicherung_ErstellenUndZurueckspielen()
    {
        Assert.Equal(1, (await Befehl("/backup")).Code); // noch keine Datenbank
        var pw = "";
        await Laufend((_, a) => { pw = Regex.Match(a, "new password: (\\S+)").Groups[1].Value; return Task.CompletedTask; }, "/demo");
        var (code, text) = await Befehl("/backup"); Assert.True(code == 0, text);
        var datei = Regex.Match(text, "Backup created: (.+)").Groups[1].Value.Trim(); Assert.True(File.Exists(datei));
        await Befehl("/reset-admin");
        await Laufend(async (h, _) => Assert.Equal(HttpStatusCode.OK, (await Anmelden(h, "demo", pw)).StatusCode)); // Passwort inzwischen anders
        (code, text) = await Befehl("/restore:" + datei); Assert.True(code == 0, text);
        await Laufend(async (h, _) =>
        {
            Assert.Equal(HttpStatusCode.Redirect, (await Anmelden(h, "demo", pw)).StatusCode);
            Assert.Contains("0.1.1", await h.GetStringAsync("/ausgabe/1/projekt.json"));
            Assert.Equal(1, (await Befehl("/restore:" + datei)).Code); // läuft noch: muss abgelehnt werden
            Assert.Contains("0.1.1", await h.GetStringAsync("/ausgabe/1/projekt.json"));
        });
        var kaputt = Path.Combine(_ordner, "kaputt.db"); await File.WriteAllTextAsync(kaputt, "keine Datenbank");
        Assert.Equal(1, (await Befehl("/restore:" + kaputt)).Code);
        await Laufend(async (h, _) => Assert.Equal(HttpStatusCode.Redirect, (await Anmelden(h, "demo", pw)).StatusCode)); // Bestand unversehrt
    }
}
