using System.Diagnostics;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;
using HubeSoft.Raumbuch.Web;
using Microsoft.Playwright;

namespace HubeSoft.Raumbuch.Tests;

/// <summary>Bedienhandbuch: vollständig in allen Sprachen, Verweise und Bilder vorhanden, Fassung unter docs\ aktuell.</summary>
public sealed partial class HandbuchTests
{
    public static readonly string Wurzel = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
    public const string Bildpfad = "../src/HSRaumbuch.Web/wwwroot/handbuch/";
    private static List<string> Alle(string text, string muster) => [.. Regex.Matches(text, muster).Select(m => m.Groups[1].Value)];

    [Theory, InlineData("de"), InlineData("en"), InlineData("es"), InlineData("fr")]
    public void Vollstaendig(string sprache)
    {
        var html = Handbuch.Seite(sprache); var (quelle, deutsch) = (Handbuch.Quelle(sprache), Handbuch.Quelle("de"));
        Assert.DoesNotContain("{{", html); Assert.DoesNotContain("bild:", html);
        Assert.All(Alle(quelle, @"\{\{(\w+)\}\}"), k => Assert.False(string.IsNullOrEmpty(Texte.In(k, sprache)) || Texte.In(k, sprache) == k, $"Text {k} fehlt"));
        // Gleiche Gliederung, Bilder und Tabellenzeilen wie im Deutschen: Fehlt beim Übersetzen ein Abschnitt, fällt es hier auf
        Assert.Equal(Alle(deutsch, @"\{#([\w-]+)\}"), Alle(quelle, @"\{#([\w-]+)\}")); Assert.Equal(Alle(deutsch, @"bild:(\w[\w-]*)"), Alle(quelle, @"bild:(\w[\w-]*)"));
        Assert.Equal(Alle(deutsch, @"(?m)^(\|)").Count, Alle(quelle, @"(?m)^(\|)").Count); Assert.Equal(Alle(deutsch, @"(?m)^(```)").Count, Alle(quelle, @"(?m)^(```)").Count);
        Assert.Equal(Alle(deutsch, @"\{\{(\w+)\}\}").Order(), Alle(quelle, @"\{\{(\w+)\}\}").Order());
        var ids = Alle(html, " id=\"([^\"]+)\""); Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.Empty(Alle(html, "href=\"#([^\"]+)\"").Except(ids));
        if (sprache != "de") Assert.DoesNotMatch(@"\b(und|oder|nicht|wird|werden|einen)\b", Regex.Replace(quelle, @"\{\{\w+\}\}", ""));
        // Ziele der Schaltfläche „?“
        Assert.Empty(new[] { "projekte", "projekt", "gebaeude", "raum", "modell", "bedarf", "kosten", "entwicklung", "baustelle", "wartung", "listen", "ausgabe", "import", "preise", "kataloge", "benutzer",
            "raum-uebersicht", "raum-3d", "raum-architektur", "raum-waende", "raum-hls", "raum-elt", "raum-abnahme", "raum-verlauf", "raum-fenster", "raum-tueren", "raum-schutz", "raum-ausstattung" }.Except(ids));
        Assert.All(Alle(quelle, @"bild:([\w-]+)"), b => Assert.True(File.Exists(Path.Combine(Wurzel, "src", "HSRaumbuch.Web", "wwwroot", "handbuch", sprache, b + ".png")), $"Bild {sprache}/{b} fehlt"));
    }

    [Theory, InlineData("de"), InlineData("en"), InlineData("es"), InlineData("fr")]
    public async Task Dateifassung_IstAktuell(string sprache)
    {
        var datei = Path.Combine(Wurzel, "docs", $"Manual.{sprache}.html"); var soll = Handbuch.Seite(sprache, Bildpfad, alsDatei: true).ReplaceLineEndings("\n");
        if (Environment.GetEnvironmentVariable("HSRB_DOKUBILDER") is { Length: > 0 }) { File.WriteAllText(datei, soll); await AlsPdf(datei); }
        Assert.True(File.Exists(datei) && File.ReadAllText(datei).ReplaceLineEndings("\n") == soll, "docs\\Manual.*.html ist veraltet: Test mit HSRB_DOKUBILDER ausführen");
        Assert.True(File.Exists(Path.ChangeExtension(datei, ".pdf")), "docs\\Manual.*.pdf fehlt");
    }

    /// <summary>Druckt die HTML-Fassung mit Lesezeichen und Seitenzahlen als PDF daneben.</summary>
    private static async Task AlsPdf(string html)
    {
        using var pw = await Playwright.CreateAsync(); await using var b = await pw.Chromium.LaunchAsync(new() { Channel = "msedge", Headless = true });
        var s = await b.NewPageAsync(new() { ColorScheme = ColorScheme.Light }); await s.GotoAsync(new Uri(html).AbsoluteUri);
        await s.EvaluateAsync("Promise.all([...document.images].map(i => { i.loading = 'eager'; return i.decode(); }))");
        await s.PdfAsync(new() { Path = Path.ChangeExtension(html, ".pdf"), Format = "A4", PrintBackground = true, Outline = true, Tagged = true, Margin = new() { Top = "16mm", Bottom = "18mm", Left = "18mm", Right = "18mm" },
            DisplayHeaderFooter = true, HeaderTemplate = "<span></span>", FooterTemplate = "<div style='width:100%;margin:0 18mm;font:8pt Segoe UI,sans-serif;color:#555;display:flex;justify-content:space-between'><span class='title'></span><span class='pageNumber'></span></div>" });
    }
}

/// <summary>Zertifikat der Webseite: selbst erzeugt, eigenes mit Zwischenzertifikat, unbrauchbare Dateien.</summary>
public sealed class ZertifikatTests : IDisposable
{
    private readonly string _ordner = Directory.CreateTempSubdirectory("hsrb-zert-").FullName;
    private byte[]? _geladen;
    public void Dispose() { try { Directory.Delete(_ordner, true); } catch (IOException) { } }

    /// <summary>Startet das Programm, liest das gesendete Zertifikat samt Kette und beendet es wieder.</summary>
    private async Task<(string Ausgabe, X509Certificate2? Blatt, List<string> Kette)> Starten(Func<HttpClient, Task<byte[]>>? laden = null)
    {
        var port = Server.FreierPort();
        using var p = Process.Start(new ProcessStartInfo(new Server().Exe, [$"/port:{port}", $"/data:{_ordner}", "/lang:en"]) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false })!;
        try
        {
            var err = p.StandardError.ReadToEndAsync(); var aus = "";
            while (await p.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(40)) is { } z) { aus += z + "\n"; if (z.Contains("is running")) break; }
            if (!aus.Contains("is running")) { await p.WaitForExitAsync(); return (aus + await err, null, []); }
            X509Certificate2? blatt = null; List<string> kette = [];
            using var tcp = new TcpClient(); await tcp.ConnectAsync("localhost", port);
            await using var s = new SslStream(tcp.GetStream(), false, (_, c, k, _) => { blatt = X509CertificateLoader.LoadCertificate(c!.GetRawCertData()); kette = [.. k!.ChainPolicy.ExtraStore.Select(x => x.Subject)]; return true; });
            await s.AuthenticateAsClientAsync("localhost");
            if (laden is not null)
            {
                using var http = new HttpClient(new HttpClientHandler { ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator }) { BaseAddress = new($"https://localhost:{port}") };
                _geladen = await laden(http);
            }
            return (aus, blatt, kette);
        }
        finally { if (!p.HasExited) { p.Kill(true); await p.WaitForExitAsync(); } }
    }
    private static bool Vertraut(X509Certificate2 blatt, X509Certificate2 stamm)
    {
        using var k = new X509Chain(); k.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust; k.ChainPolicy.CustomTrustStore.Add(stamm); k.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        return k.Build(blatt);
    }

    [Fact]
    public async Task SelbstErzeugt_PasstZumEingetragenenAussteller()
    {
        var (_, blatt, _) = await Starten(); using var ca = X509CertificateLoader.LoadCertificateFromFile(Path.Combine(_ordner, "https.cer"));
        Assert.True(Vertraut(blatt!, ca)); Assert.True(blatt!.MatchesHostname("localhost")); Assert.True(blatt.MatchesHostname(System.Net.Dns.GetHostName()));
        Assert.True(ca.Extensions.OfType<X509BasicConstraintsExtension>().Single().CertificateAuthority); // sonst nehmen Android, iOS und Firefox es nicht an
        Assert.True((blatt.NotAfter - blatt.NotBefore).TotalDays <= 825);
        Assert.DoesNotContain(X509CertificateLoader.LoadPkcs12CollectionFromFile(Path.Combine(_ordner, "https.pfx"), null), z => z.HasPrivateKey && z.Subject == ca.Subject);
        var (_, zweites, _) = await Starten(); Assert.Equal(blatt.Thumbprint, zweites!.Thumbprint); // bleibt über Neustarts gleich
    }

    [Fact]
    public async Task AusVersion100_BleibtInGebrauchUndLaesstSichLaden()
    {
        using var k = RSA.Create(2048); var a = new CertificateRequest("CN=localhost, O=HS-Raumbuch", k, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var alt = a.CreateSelfSigned(DateTimeOffset.Now.AddDays(-1), DateTimeOffset.Now.AddDays(400)); File.WriteAllBytes(Path.Combine(_ordner, "https.pfx"), alt.Export(X509ContentType.Pfx));
        var (_, blatt, _) = await Starten(http => http.GetByteArrayAsync("/zertifikat")); Assert.Equal(alt.Thumbprint, blatt!.Thumbprint);
        Assert.Equal(alt.RawData, _geladen); // nur der öffentliche Teil
    }

    [Fact]
    public async Task Eigenes_MitZwischenzertifikatUndVerstaendlichenFehlern()
    {
        CertificateRequest Antrag(string name, RSA k, bool ca) { var a = new CertificateRequest("CN=" + name, k, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1); a.CertificateExtensions.Add(new X509BasicConstraintsExtension(ca, false, 0, true)); return a; }
        using RSA k1 = RSA.Create(2048), k2 = RSA.Create(2048), k3 = RSA.Create(2048); var (ab, bis) = (DateTimeOffset.Now.AddDays(-1), DateTimeOffset.Now.AddDays(20)); var zwischenname = $"HSRB-Test Zwischenstelle {Guid.NewGuid():N}";
        using var stamm = Antrag("HSRB-Test Stamm", k1, true).CreateSelfSigned(ab, bis);
        using var zwischen = Antrag(zwischenname, k2, true).Create(stamm, ab, bis.AddMinutes(-1), [1, 2, 3]).CopyWithPrivateKey(k2);
        var san = new SubjectAlternativeNameBuilder(); san.AddDnsName("localhost"); var b = Antrag("localhost", k3, false); b.CertificateExtensions.Add(san.Build());
        using var blatt = b.Create(zwischen, ab, bis.AddMinutes(-2), [4, 5, 6]).CopyWithPrivateKey(k3);
        void Schreiben(X509Certificate2Collection c, string pw) { File.WriteAllBytes(Path.Combine(_ordner, "eigen.pfx"), c.Export(X509ContentType.Pfx, "geheim")!); File.WriteAllText(Path.Combine(_ordner, "settings.json"), $$"""{ "Certificate": "eigen.pfx", "CertificatePassword": "{{pw}}" }"""); }
        try
        {
            Schreiben([blatt, X509CertificateLoader.LoadCertificate(zwischen.RawData), X509CertificateLoader.LoadCertificate(stamm.RawData)], "geheim");
            var (_, da, kette) = await Starten(); Assert.Equal(blatt.Thumbprint, da!.Thumbprint); Assert.Contains("CN=" + zwischenname, kette);
        }
        finally // Windows merkt sich gesendete Zwischenzertifikate im Benutzerspeicher
        {
            using var speicher = new X509Store(StoreName.CertificateAuthority, StoreLocation.CurrentUser); speicher.Open(OpenFlags.ReadWrite);
            foreach (var z in speicher.Certificates.Where(z => z.Subject == "CN=" + zwischenname)) speicher.Remove(z);
        }
        Schreiben([blatt], "falsch"); var (text, ohne, _) = await Starten(); Assert.Null(ohne); Assert.Contains("eigen.pfx", text); Assert.DoesNotContain("   at ", text);
        Schreiben([X509CertificateLoader.LoadCertificate(blatt.RawData)], "geheim"); (text, ohne, _) = await Starten(); Assert.Null(ohne); Assert.Contains("private key", text);
        File.Delete(Path.Combine(_ordner, "eigen.pfx")); (text, ohne, _) = await Starten(); Assert.Null(ohne); Assert.Contains("eigen.pfx", text);
    }
}
