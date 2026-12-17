using HotelManagementApp.BUS;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelManagementApp.Api.Controllers;

[ApiController, Route("api/access")]
public sealed class AccessController(AccessService service, IAccessStore store) : ControllerBase
{
    private string Actor => User.Identity!.Name!;

    [HttpGet, Authorize("access")]
    public Task<DirectoryData> Get() => store.Directory();

    [HttpGet("audit"), Authorize("audit")]
    public Task<AuditEntry[]> Audit() => store.Audit();

    [HttpPost("accounts"), Authorize("access")]
    public Task Create(NewAccount data) => service.Create(Actor, data);

    [HttpPut("accounts/{username}"), Authorize("access")]
    public Task Assign(string username, Assignment data) => service.Assign(Actor, username, data);

    [HttpPut("roles/{role:int}"), Authorize("access")]
    public Task Permissions(int role, [FromBody] int[] ids) => store.GrantRole(Actor, role, ids);
}
