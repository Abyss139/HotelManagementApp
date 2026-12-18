using HotelManagementApp.BUS;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelManagementApp.Api.Controllers;

[ApiController]
[Route("api/rules")]
[Authorize("rules")]
public sealed class RulesController(RulesService service) : ControllerBase
{
    private string Actor => User.Identity!.Name!;

    [HttpGet]
    public Task<RulesSnapshotDto> Get() => service.GetRules();

    [HttpPost("room-types")]
    public Task<RoomTypeDto> CreateRoomType([FromBody] RoomTypeInput input) =>
        service.CreateRoomType(Actor, input);

    [HttpPut("room-types/{id:int}")]
    public Task<RoomTypeDto> UpdateRoomType(int id, [FromBody] RoomTypeInput input) =>
        service.UpdateRoomType(Actor, id, input);

    [HttpPost("guest-types")]
    public Task<GuestTypeDto> CreateGuestType([FromBody] GuestTypeInput input) =>
        service.CreateGuestType(Actor, input);

    [HttpPut("guest-types/{id:int}")]
    public Task<GuestTypeDto> UpdateGuestType(int id, [FromBody] GuestTypeInput input) =>
        service.UpdateGuestType(Actor, id, input);

    [HttpPut("max-guests")]
    public async Task<object> UpdateMaxGuests([FromBody] MaxGuestsInput input)
    {
        var value = await service.UpdateMaxGuests(Actor, input.MaxGuests);
        return new { maxGuestsPerRoom = value };
    }

    [HttpPost("surcharges/batch")]
    public Task<SurchargeDto[]> SaveSurchargesBatch([FromBody] SurchargeBatchItem[] items) =>
        service.SaveSurchargesBatch(Actor, items);
}

