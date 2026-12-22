using System.Net;
using System.Security.Cryptography;
using HubeSoft.Raumbuch.Daten;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HubeSoft.Raumbuch.Web.Dienste;

public static class Konten
{
    private static readonly SemaphoreSlim Sperre = new(1, 1);
    /// <summary>Einmal wahr, bleibt es wahr: Das letzte Verwalterkonto lässt sich nicht löschen.</summary>
    public static bool Eingerichtet { get; private set; }

    public static async Task<bool> VorhandenAsync(IServiceProvider s) => Eingerichtet = Eingerichtet || await s.GetRequiredService<UserManager<Benutzer>>().Users.AnyAsync();

    /// <summary>Das erste Konto darf nur direkt am Server entstehen, sonst käme ein Fremder im Netz zuvor.</summary>
    public static bool AmServer(HttpContext c) => c.Connection.RemoteIpAddress is { } ip && (IPAddress.IsLoopback(ip) || ip.Equals(c.Connection.LocalIpAddress));

    public static async Task<IdentityResult> ErstesAsync(UserManager<Benutzer> u, string name, string anzeige, string passwort)
    {
        await Sperre.WaitAsync();
        try
        {
            if (await u.Users.AnyAsync()) return IdentityResult.Failed(new IdentityError { Code = "Vorhanden", Description = Texte.T("U_SchonEingerichtet") });
            var r = await u.CreateAsync(new() { UserName = name.Trim(), Anzeigename = anzeige.Trim(), IstAdmin = true }, passwort);
            Eingerichtet |= r.Succeeded;
            return r;
        }
        finally { Sperre.Release(); }
    }

    public static async Task<int> ZuruecksetzenAsync(UserManager<Benutzer> u, string? name)
    {
        var b = string.IsNullOrWhiteSpace(name) ? await u.Users.Where(x => x.IstAdmin).OrderBy(x => x.UserName).FirstOrDefaultAsync() : await u.FindByNameAsync(name);
        if (b is null) { Console.Error.WriteLine(Texte.F("C_KeinKonto", name)); return 1; }
        var passwort = Neu();
        await u.ResetPasswordAsync(b, await u.GeneratePasswordResetTokenAsync(b), passwort);
        b.IstAdmin = b.Aktiv = true; await u.UpdateAsync(b); await u.SetLockoutEndDateAsync(b, null);
        Console.WriteLine(Texte.F("C_Passwort", b.UserName, passwort));
        return 0;
    }

    /// <summary>Legt das Beispielprojekt an. Ohne Konto entsteht dabei „demo“ mit zufälligem, nur in der Konsole gezeigtem Passwort.</summary>
    public static async Task DemoAsync(UserManager<Benutzer> u, Raumbuchdienst dienst, RaumbuchKontext db)
    {
        if (await db.Projekte.AnyAsync()) return;
        var b = await u.Users.FirstOrDefaultAsync(x => x.IstAdmin && x.Aktiv);
        if (b is null)
        {
            var passwort = Neu();
            await u.CreateAsync(b = new() { UserName = "demo", Anzeigename = "Demo", IstAdmin = true }, passwort);
            Console.WriteLine(Texte.F("C_Passwort", "demo", passwort));
        }
        await Demodaten.AnlegenAsync(dienst, new(b.Id, b.Anzeigename));
    }

    public static string Neu() => RandomNumberGenerator.GetString("abcdefghjkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789", 16);

    /// <summary>Fehler von Identity in der gewählten Sprache.</summary>
    public static string Fehler(IdentityResult r) => string.Join(" ", r.Errors.Select(e => e.Code switch
    {
        "PasswordTooShort" => Texte.F("U_PasswortKurz", 10), "PasswordRequiresUniqueChars" => Texte.F("U_PasswortZeichen", 4),
        "DuplicateUserName" => Texte.T("Pruef_Doppelt"), "InvalidUserName" => Texte.T("Pruef_Ungueltig"), "PasswordMismatch" => Texte.T("U_PasswortFalsch"),
        "Vorhanden" => e.Description, _ => Texte.T("U_Fehler")
    }).Distinct());
}
