using System.Security.Claims;
using System.Security.Cryptography;
using HotelManagementApp.BUS;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Caching.Memory;

namespace HotelManagementApp.Api;

// Only the session ID is sent to the browser, inside the protected authentication cookie.
public sealed class HotelSession(IMemoryCache cache, IAccessStore store) : CookieAuthenticationEvents
{
    private sealed record Ticket(string Username, DateTime Version, int Role);
    public Credentials? User { get; private set; }
    public int Role { get; private set; }
    public string[] Permissions { get; private set; } = [];

    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var id = context.Principal?.FindFirstValue(ClaimTypes.Sid);
        if (id != null && cache.TryGetValue<Ticket>(id, out var ticket) && ticket != null)
        {
            var user = await store.Find(ticket.Username);
            if (user != null && !user.Account.Locked && user.Version == ticket.Version &&
                (ticket.Role == 0 || user.Account.Roles.Contains(ticket.Role)))
            {
                await Load(user, ticket.Role);
                context.ReplacePrincipal(Principal(id));
                return;
            }
            cache.Remove(id);
        }
        context.RejectPrincipal();
    }

    private async Task Load(Credentials user, int role)
    {
        User = user;
        Role = role;
        Permissions = role == 0 || user.Account.MustChange ? [] : await store.Permissions(role);
    }

    private ClaimsPrincipal Principal(string id)
    {
        var identity = new ClaimsIdentity(CookieAuthenticationDefaults.AuthenticationScheme);
        identity.AddClaim(new(ClaimTypes.Sid, id));
        identity.AddClaim(new(ClaimTypes.Name, User!.Account.Username));
        identity.AddClaims(Permissions.Select(p => new Claim("permission", p)));
        return new(identity);
    }

    public async Task Start(HttpContext context, Credentials user, int role)
    {
        Forget(context);
        await Load(user, role);
        var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        cache.Set(id, new Ticket(user.Account.Username, user.Version, role), TimeSpan.FromHours(8));
        await context.SignInAsync(Principal(id));
    }

    public void Forget(HttpContext context)
    {
        if (context.User.FindFirstValue(ClaimTypes.Sid) is { } id) cache.Remove(id);
    }

    public async Task<object> Describe()
    {
        var account = User!.Account;
        var roles = (await store.Roles()).Where(r => account.Roles.Contains(r.Id));
        return new { account.Username, account.Name, account.MustChange, roles, Role, Permissions };
    }

    public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context)
    {
        context.Response.StatusCode = 403;
        return Task.CompletedTask;
    }

    public override Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context)
    {
        context.Response.StatusCode = 401;
        return Task.CompletedTask;
    }
}
