using System.Globalization;
using System.Net;
using System.Reflection;
using System.Threading.RateLimiting;
using HubeSoft.Raumbuch;
using HubeSoft.Raumbuch.Daten;
using HubeSoft.Raumbuch.Web;
using HubeSoft.Raumbuch.Web.Dienste;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;

Console.OutputEncoding = System.Text.Encoding.UTF8;
var aufruf = new Aufruf(args);
var sprache = aufruf.Wert("lang")?.ToLowerInvariant();
if (sprache is not null && !Texte.Sprachen.Contains(sprache)) { aufruf.Unbekannt.Add("/lang:" + sprache); sprache = null; }
CultureInfo.CurrentUICulture = new(sprache ?? (Texte.Sprachen.Contains(Texte.Sprache) ? Texte.Sprache : "en"));
var version = Assembly.GetExecutingAssembly().GetName().Version!.ToString(3);
if (aufruf.Hat("version")) { Console.WriteLine($"HS-Raumbuch {version}"); return 0; }
if (aufruf.Hat("help") || aufruf.Hat("?") || aufruf.Unbekannt.Count > 0)
{
    foreach (var u in aufruf.Unbekannt) Console.Error.WriteLine(Texte.F("C_Unbekannt", u));
    Console.WriteLine($"HS-Raumbuch {version}\n\n{Texte.T("C_Hilfe").Replace("\\n", "\n")}");
    return aufruf.Unbekannt.Count > 0 ? 2 : 0;
}

var ordner = Path.GetFullPath(aufruf.Wert("data") ?? Pfade.Standard);
Einstellungen einstellungen;
try { Directory.CreateDirectory(ordner); einstellungen = Einstellungen.Laden(ordner); }
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException) { Melden(Texte.F("C_Ordner", ordner, ex.Message)); return 1; }
if (aufruf.Wert("port") is { } portText)
{
    if (!int.TryParse(portText, out var port) || port is < 1 or > 65535) { Console.Error.WriteLine(Texte.F("C_Unbekannt", "/port:" + portText)); return 2; }
    einstellungen.Port = port;
}
var pfade = new Pfade(ordner, string.IsNullOrWhiteSpace(einstellungen.BackupFolder) ? Path.Combine(ordner, "backup") : einstellungen.BackupFolder);

if (aufruf.Hat("backup") || aufruf.Hat("restore"))
{
    try
    {
        if (aufruf.Wert("restore") is { Length: > 0 } quelle) { await Datenbankpflege.ZurueckspielenAsync(Path.GetFullPath(quelle), pfade.Datenbank, pfade.Sicherungen); Console.WriteLine(Texte.F("C_Zurueck", quelle)); return 0; }
        if (aufruf.Hat("restore") || !File.Exists(pfade.Datenbank)) { Console.Error.WriteLine(Texte.F("C_KeineDatei", pfade.Datenbank)); return 1; }
        Console.WriteLine(Texte.F("C_Gesichert", await Datenbankpflege.SichernAsync(pfade.Datenbank, aufruf.Wert("backup") is { Length: > 0 } z ? Path.GetFullPath(z) : pfade.Sicherungen, "manuell")));
        return 0;
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or Microsoft.Data.Sqlite.SqliteException) { Console.Error.WriteLine(Texte.F("C_Fehler", ex.Message)); return 1; }
}

var builder = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = AppContext.BaseDirectory, ApplicationName = "HS-Raumbuch" });
builder.Host.UseWindowsService(o => o.ServiceName = "HS-Raumbuch");
if (File.Exists(Path.Combine(AppContext.BaseDirectory, "HS-Raumbuch.staticwebassets.runtime.json"))) builder.WebHost.UseStaticWebAssets(); // nur beim Start aus dem Entwicklungsordner
builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning).AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning);
builder.WebHost.UseKestrel(k =>
{
    k.AddServerHeader = false;
    k.Limits.MaxRequestBodySize = 1_000_000; // Dateien kommen in Teilen über die Blazor-Verbindung
    var z = k.ApplicationServices.GetRequiredService<Serverzertifikat>();
    k.ListenAnyIP(einstellungen.Port, l => l.UseHttps(o => (o.ServerCertificate, o.ServerCertificateChain) = (z.Blatt, z.Kette)));
});

var d = builder.Services;
d.AddSingleton(_ => Zertifikat.Laden(einstellungen, ordner));
d.AddSingleton(einstellungen).AddSingleton(pfade).AddSingleton<Aenderungsmelder>().AddSingleton<Anwesenheit>().AddSingleton(new Modellablage(pfade.Modelle)).AddSingleton<Raumbuchdienst>().AddSingleton<Katalogspeicher>().AddSingleton<Benutzerverwaltung>().AddScoped<Sitzung>();
d.AddSingleton<Sicherungsdienst>().AddHostedService(s => s.GetRequiredService<Sicherungsdienst>());
d.AddDbContextFactory<RaumbuchKontext>(o => o.UseSqlite(RaumbuchKontext.Verbindung(pfade.Datenbank)));
var schutz = d.AddDataProtection().SetApplicationName("HS-Raumbuch").PersistKeysToFileSystem(new(Path.Combine(ordner, "keys")));
if (OperatingSystem.IsWindows()) schutz.ProtectKeysWithDpapi(protectToLocalMachine: true);
d.AddIdentityCore<Benutzer>(o =>
{
    o.Password = new() { RequiredLength = 10, RequireDigit = false, RequireLowercase = false, RequireUppercase = false, RequireNonAlphanumeric = false, RequiredUniqueChars = 4 };
    o.Lockout = new() { MaxFailedAccessAttempts = 5, DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15), AllowedForNewUsers = true };
    o.User.AllowedUserNameCharacters = "";
}).AddEntityFrameworkStores<RaumbuchKontext>().AddSignInManager<Anmeldepruefer>().AddClaimsPrincipalFactory<Merkmale>().AddDefaultTokenProviders();
d.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(1));
d.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies(k => k.ApplicationCookie!.Configure(o =>
{
    o.LoginPath = "/anmelden"; o.AccessDeniedPath = "/kein-zugriff"; o.LogoutPath = "/abmelden"; o.ReturnUrlParameter = "zurueck";
    o.Cookie.Name = "HSRaumbuch"; o.Cookie.HttpOnly = true; o.Cookie.SecurePolicy = CookieSecurePolicy.Always; o.Cookie.SameSite = SameSiteMode.Lax;
    o.ExpireTimeSpan = TimeSpan.FromHours(12); o.SlidingExpiration = true;
}));
d.AddAuthorization();
d.AddCascadingAuthenticationState().AddScoped<AuthenticationStateProvider, Nachpruefer>();
d.AddRazorComponents().AddInteractiveServerComponents(o => o.DisconnectedCircuitRetentionPeriod = TimeSpan.FromMinutes(5));
d.AddAntiforgery(o => { o.Cookie.Name = "HSRaumbuch.Form"; o.Cookie.SecurePolicy = CookieSecurePolicy.Always; });
d.Configure<RequestLocalizationOptions>(o =>
{
    o.SetDefaultCulture(sprache ?? "en").AddSupportedCultures(Texte.Sprachen).AddSupportedUICultures(Texte.Sprachen);
    o.RequestCultureProviders = sprache is null ? [new CookieRequestCultureProvider(), new AcceptLanguageHeaderRequestCultureProvider()] : [new CookieRequestCultureProvider()];
});
d.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(c => HttpMethods.IsPost(c.Request.Method) && (c.Request.Path.StartsWithSegments("/anmelden") || c.Request.Path.StartsWithSegments("/passwort"))
        ? RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString() ?? "", _ => new() { PermitLimit = 30, Window = TimeSpan.FromMinutes(1) })
        : RateLimitPartition.GetNoLimiter(""));
});

WebApplication app;
try
{
    app = builder.Build();
    await using var bereich = app.Services.CreateAsyncScope();
    await using var db = await bereich.ServiceProvider.GetRequiredService<IDbContextFactory<RaumbuchKontext>>().CreateDbContextAsync();
    await Datenbankpflege.VorbereitenAsync(db, pfade.Datenbank, pfade.Sicherungen);
    var konten = bereich.ServiceProvider.GetRequiredService<UserManager<Benutzer>>();
    if (aufruf.Hat("reset-admin")) return await Konten.ZuruecksetzenAsync(konten, aufruf.Wert("reset-admin"));
    if (aufruf.Hat("demo")) await Konten.DemoAsync(konten, app.Services.GetRequiredService<Raumbuchdienst>(), db);
    app.Services.GetRequiredService<Serverzertifikat>(); // jetzt laden, damit Fehler verständlich gemeldet werden
}
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Microsoft.Data.Sqlite.SqliteException or System.Security.Cryptography.CryptographicException) { Melden(Texte.F("C_Fehler", ex.Message)); return 1; }

app.UseExceptionHandler("/fehler", createScopeForErrors: true);
app.Use(async (c, weiter) =>
{
    var h = c.Response.Headers;
    h.XContentTypeOptions = "nosniff"; h["Referrer-Policy"] = "same-origin"; h.XFrameOptions = "DENY";
    h.ContentSecurityPolicy = "default-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
    // Der IFC-Leser läuft in einem eigenen Thread mit eigener Richtlinie; nur er darf WebAssembly ausführen
    if (c.Request.Path.Value is { } w && w.StartsWith("/ifc-leser.", StringComparison.Ordinal) && w.EndsWith(".js", StringComparison.Ordinal)) h.ContentSecurityPolicy += "; script-src 'self' 'wasm-unsafe-eval'";
    await weiter();
});
app.UseRequestLocalization();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();
// Ohne Konto führt jede Seite zur Einrichtung
app.Use(async (c, weiter) =>
{
    if (!Konten.Eingerichtet && HttpMethods.IsGet(c.Request.Method) && c.GetEndpoint()?.Metadata.GetMetadata<Microsoft.AspNetCore.Components.Endpoints.ComponentTypeMetadata>() is { } s && s.Type != typeof(HubeSoft.Raumbuch.Web.Konto.Einrichtung)
        && !await Konten.VorhandenAsync(c.RequestServices)) { c.Response.Redirect("/einrichtung"); return; }
    await weiter();
});
app.MapStaticAssets().AllowAnonymous();
Ausgabeendpunkte.Zuordnen(app);
app.MapPost("/abmelden", async (SignInManager<Benutzer> s) => { await s.SignOutAsync(); return Results.LocalRedirect("/anmelden"); });
app.MapRazorComponents<App>().AddInteractiveServerRenderMode(o => o.ContentSecurityFrameAncestorsPolicy = null); // steht schon strenger in der Kopfzeile oben

app.Lifetime.ApplicationStarted.Register(() => Console.WriteLine(Texte.F("C_Laeuft", $"https://{Dns.GetHostName()}:{einstellungen.Port}/", $"https://localhost:{einstellungen.Port}/", ordner)));
try { await app.RunAsync(); return 0; }
catch (Exception ex) when (ex is IOException or System.Security.Cryptography.CryptographicException) { Melden(Texte.F("C_Fehler", ex.Message)); return 1; }

// Als Dienst sieht niemand die Konsole, deshalb zusätzlich ins Ereignisprotokoll
static void Melden(string text)
{
    Console.Error.WriteLine(text);
    if (!OperatingSystem.IsWindows() || !Microsoft.Extensions.Hosting.WindowsServices.WindowsServiceHelpers.IsWindowsService()) return;
    try { System.Diagnostics.EventLog.WriteEntry("HS-Raumbuch", text, System.Diagnostics.EventLogEntryType.Error); }
    catch (Exception ex) when (ex is System.Security.SecurityException or InvalidOperationException or System.ComponentModel.Win32Exception) { }
}
