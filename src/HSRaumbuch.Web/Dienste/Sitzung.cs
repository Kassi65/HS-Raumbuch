using System.Globalization;
using System.Security.Claims;
using HubeSoft.Raumbuch.Daten;
using HubeSoft.Raumbuch.Fachlogik;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace HubeSoft.Raumbuch.Web.Dienste;

/// <summary>Auswahlwerte für alle Sitzungen; nach einer Katalogänderung neu geladen.</summary>
public sealed class Katalogspeicher(Raumbuchdienst dienst)
{
    private volatile Werte? _werte;
    public async Task<Werte> WerteAsync() => _werte ??= new(await dienst.KatalogAsync());
    public void Leeren() => _werte = null;
}

/// <summary>Zustand einer Browsersitzung.</summary>
public sealed class Sitzung(AuthenticationStateProvider auth, ILogger<Sitzung> log)
{
    private readonly CultureInfo _kultur = CultureInfo.CurrentCulture, _sprache = CultureInfo.CurrentUICulture;

    /// <summary>
    /// Für Ereignisse aus anderen Sitzungen: Sie bringen deren Sprache mit. Ohne diese Umschaltung
    /// erschiene die Seite nach einer fremden Änderung in der Sprache des anderen Nutzers.
    /// </summary>
    public async Task InMeinerSprache(Func<Task> tun)
    {
        (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (_kultur, _sprache);
        await tun();
    }
    public Task InMeinerSprache(Action tun) => InMeinerSprache(() => { tun(); return Task.CompletedTask; });

    public async Task<Nutzer> NutzerAsync() => Nutzer((await auth.GetAuthenticationStateAsync()).User);

    public static Nutzer Nutzer(ClaimsPrincipal p) => new(p.FindFirstValue(ClaimTypes.NameIdentifier) ?? "", p.FindFirstValue("Anzeigename") ?? p.Identity?.Name ?? "");

    /// <summary>Verständliche Meldung zu einem Fehler. Unerwartetes wird protokolliert, aber nicht im Wortlaut gezeigt.</summary>
    public string Meldung(Exception ex)
    {
        switch (ex)
        {
            case PruefException p: return string.Join(" ", p.Meldungen.Select(m => (p.Satz is { } s && m.Feld.Length > 0 ? $"{Texte.Art(s.GetType())} – {Texte.Feld(s.GetType(), m.Feld)}: " : "") + Texte.F(m.Schluessel, m.Werte)));
            case KonfliktException k: return Texte.F("U_KonfliktKurz", k.Aktuell.GeaendertVon);
            case KeinZugriffException: return Texte.T("U_KeinZugriff");
            case NichtGefundenException: return Texte.T("U_NichtGefunden");
            case InvalidDataException d when d.Message.StartsWith("I_", StringComparison.Ordinal): return Texte.T(d.Message);
            case DbUpdateException { InnerException: SqliteException { SqliteErrorCode: 19 } }: return Texte.T("Pruef_Doppelt");
        }
        log.LogError(ex, "Unerwarteter Fehler");
        return Texte.T("U_Fehler");
    }
}
