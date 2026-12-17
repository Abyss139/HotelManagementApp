using HotelManagementApp.BUS;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace HotelManagementApp.Api.Controllers;

[ApiController, Authorize, Route("api/session")]
public sealed class SessionController(HotelSession session, AccessService service, IAccessStore store) : ControllerBase
{
    public record LoginRequest(string Username, string Password);
    public record PasswordRequest(string Current, string Password);
    public record Selection(int Role);

    [HttpGet]
    public Task<object> Current() => session.Describe();

    [HttpPost, AllowAnonymous, EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var user = await service.Login(request.Username, request.Password);
        if (user is null) return Unauthorized();
        await session.Start(HttpContext, user, user.Account.Roles.Length == 1 ? user.Account.Roles[0] : 0);
        return Ok(await session.Describe());
    }

    [HttpPost("password"), EnableRateLimiting("login")]
    public async Task<IActionResult> Password(PasswordRequest request)
    {
        var current = session.User!;
        await service.ChangePassword(current, request.Current, request.Password);
        session.Forget(HttpContext);
        await HttpContext.SignOutAsync();
        return NoContent();
    }

    [HttpPost("role")]
    public async Task<IActionResult> Select(Selection selection)
    {
        var user = session.User!;
        if (user.Account.MustChange || !user.Account.Roles.Contains(selection.Role)) return Forbid();
        await store.Log(user.Account.Username, "Chọn vai trò", selection.Role.ToString());
        await session.Start(HttpContext, user, selection.Role);
        return Ok(await session.Describe());
    }

    [HttpDelete]
    public async Task<IActionResult> Logout()
    {
        session.Forget(HttpContext);
        await HttpContext.SignOutAsync();
        var name = session.User!.Account.Username;
        await store.Log(name, "Đăng xuất", name);
        return NoContent();
    }
}
