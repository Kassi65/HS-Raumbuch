using System.Security.Claims;
using HubeSoft.Raumbuch.Daten;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace HubeSoft.Raumbuch.Web.Dienste;

public sealed class Merkmale(UserManager<Benutzer> u, IOptions<IdentityOptions> o) : UserClaimsPrincipalFactory<Benutzer>(u, o)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(Benutzer b)
    {
        var i = await base.GenerateClaimsAsync(b);
        i.AddClaim(new("Anzeigename", string.IsNullOrWhiteSpace(b.Anzeigename) ? b.UserName ?? "" : b.Anzeigename));
        if (b.IstAdmin) i.AddClaim(new(ClaimTypes.Role, "Admin"));
        return i;
    }
}

public sealed class Anmeldepruefer(UserManager<Benutzer> u, IHttpContextAccessor h, IUserClaimsPrincipalFactory<Benutzer> f, IOptions<IdentityOptions> o, ILogger<SignInManager<Benutzer>> l,
    Microsoft.AspNetCore.Authentication.IAuthenticationSchemeProvider s, IUserConfirmation<Benutzer> k) : SignInManager<Benutzer>(u, h, f, o, l, s, k)
{
    public override async Task<bool> CanSignInAsync(Benutzer b) => b.Aktiv && await base.CanSignInAsync(b);
}

/// <summary>Beendet offene Sitzungen, wenn das Konto gesperrt oder das Passwort geändert wurde.</summary>
public sealed class Nachpruefer(ILoggerFactory l, IServiceScopeFactory bereiche, IOptions<IdentityOptions> o) : RevalidatingServerAuthenticationStateProvider(l)
{
    protected override TimeSpan RevalidationInterval => TimeSpan.FromMinutes(1);
    protected override async Task<bool> ValidateAuthenticationStateAsync(AuthenticationState z, CancellationToken ende)
    {
        await using var b = bereiche.CreateAsyncScope();
        var u = b.ServiceProvider.GetRequiredService<UserManager<Benutzer>>();
        return await u.GetUserAsync(z.User) is { Aktiv: true } n && z.User.FindFirstValue(o.Value.ClaimsIdentity.SecurityStampClaimType) == await u.GetSecurityStampAsync(n);
    }
}
