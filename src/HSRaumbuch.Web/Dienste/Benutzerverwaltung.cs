using HubeSoft.Raumbuch.Daten;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HubeSoft.Raumbuch.Web.Dienste;

/// <summary>Kontenpflege durch Verwalter. Jeder Aufruf prüft das Recht erneut und nutzt einen eigenen Datenbankkontext.</summary>
public sealed class Benutzerverwaltung(IServiceScopeFactory bereiche, Raumbuchdienst dienst)
{
    /// <returns>Fehlertext oder null.</returns>
    public async Task<string?> SpeichernAsync(Nutzer n, string? id, string name, string anzeige, bool admin, bool aktiv, string? passwort)
    {
        if (!await dienst.IstAdminAsync(n)) throw new KeinZugriffException();
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(anzeige) || id is null && string.IsNullOrEmpty(passwort)) return Texte.T("Pruef_Pflicht");
        await using var b = bereiche.CreateAsyncScope();
        var u = b.ServiceProvider.GetRequiredService<UserManager<Benutzer>>();
        if (id is null)
        {
            var neu = await u.CreateAsync(new() { UserName = name.Trim(), Anzeigename = anzeige.Trim(), IstAdmin = admin, Aktiv = aktiv }, passwort!);
            return neu.Succeeded ? null : Konten.Fehler(neu);
        }
        var x = await u.FindByIdAsync(id) ?? throw new NichtGefundenException();
        if (x.IstAdmin && x.Aktiv && !(admin && aktiv) && !await u.Users.AnyAsync(y => y.Id != id && y.IstAdmin && y.Aktiv)) return Texte.T("U_LetzterAdmin");
        (x.UserName, x.Anzeigename, x.IstAdmin, x.Aktiv) = (name.Trim(), anzeige.Trim(), admin, aktiv);
        var r = await u.UpdateAsync(x);
        if (r.Succeeded && !string.IsNullOrEmpty(passwort))
        {
            r = await u.ResetPasswordAsync(x, await u.GeneratePasswordResetTokenAsync(x), passwort);
            if (r.Succeeded) await u.SetLockoutEndDateAsync(x, null);
        }
        if (r.Succeeded) await u.UpdateSecurityStampAsync(x); // offene Sitzungen melden sich neu an
        return r.Succeeded ? null : Konten.Fehler(r);
    }

    public async Task<string?> LoeschenAsync(Nutzer n, string id)
    {
        if (!await dienst.IstAdminAsync(n)) throw new KeinZugriffException();
        if (id == n.Id) return Texte.T("U_NichtSelbst");
        await using var b = bereiche.CreateAsyncScope();
        var u = b.ServiceProvider.GetRequiredService<UserManager<Benutzer>>();
        var r = await u.DeleteAsync(await u.FindByIdAsync(id) ?? throw new NichtGefundenException());
        return r.Succeeded ? null : Konten.Fehler(r);
    }
}
