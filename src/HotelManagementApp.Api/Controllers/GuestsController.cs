using HotelManagementApp.BUS;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelManagementApp.Api.Controllers;

[ApiController]
[Route("api/guests")]
public sealed class GuestsController(GuestService service) : ControllerBase
{
    private string Actor => User.Identity!.Name!;

    [HttpGet("types"), Authorize("rooms")]
    public Task<GuestTypeDto[]> Types() => service.GuestTypes();

    [HttpGet, Authorize("guests")]
    public Task<PagedResult<GuestDto>> Search(
        [FromQuery] string? q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20) =>
        service.Search(q, page, pageSize);

    [HttpPost, Authorize("guests")]
    public Task<GuestDto> Create([FromBody] GuestInput input) =>
        service.Create(Actor, input);

    [HttpPut("{id:int}"), Authorize("guests")]
    public Task<GuestDto> Update(int id, [FromBody] GuestInput input) =>
        service.Update(Actor, id, input);

    [HttpGet("history"), Authorize("guests")]
    public Task<PagedResult<StayHistoryItem>> History(
        [FromQuery] string? q,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20) =>
        service.History(q, null, from, to, page, pageSize);

    [HttpGet("{id:int}/history"), Authorize("guests")]
    public Task<PagedResult<StayHistoryItem>> GuestHistory(
        int id,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20) =>
        service.History(null, id, from, to, page, pageSize);
}

