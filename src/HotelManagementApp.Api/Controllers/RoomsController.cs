using HotelManagementApp.BUS;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelManagementApp.Api.Controllers;

[ApiController]
[Route("api/rooms")]
public sealed class RoomsController(RoomSearch demoSearch, IServiceProvider services) : ControllerBase
{
    private string Actor => User.Identity?.Name ?? "system";

    [HttpGet, Authorize("rooms")]
    public async Task<IActionResult> Get(
        [FromQuery] string? number,
        [FromQuery] string? type,
        [FromQuery] string? status,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] DateOnly? start,
        [FromQuery] DateOnly? end)
    {
        var roomService = services.GetService<RoomService>();
        if (roomService is null)
            return Ok(demoSearch.Find(type));

        var items = await roomService.Query(new RoomQuery(number, type, status, minPrice, maxPrice, start, end));
        return Ok(items);
    }

    public record CleaningConfirmation(DateTimeOffset? StartedAt);

    [HttpPost("{id:int}/finish-cleaning"), Authorize("stays")]
    public Task FinishCleaning(int id, CleaningConfirmation input) =>
        services.GetRequiredService<RoomService>().FinishCleaning(Actor, id, input.StartedAt);

    [HttpGet("guest-limit"), Authorize("rooms")]
    public Task<int> GuestLimit() =>
        services.GetRequiredService<FrontDeskService>().MaxGuestsPerRoom();

    [HttpGet("types"), Authorize("rooms")]
    public Task<RoomTypeDto[]> Types() =>
        services.GetRequiredService<RoomService>().RoomTypes();

    [HttpPost("batch"), Authorize("catalog")]
    public Task<RoomItem[]> CreateBatch([FromBody] RoomBatchItem[] items) =>
        services.GetRequiredService<RoomService>().CreateBatch(Actor, items);
}
