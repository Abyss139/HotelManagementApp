using HotelManagementApp.BUS;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelManagementApp.Api.Controllers;

[ApiController]
[Route("api/reservations")]
public sealed class ReservationsController(FrontDeskService service) : ControllerBase
{
    private string Actor => User.Identity!.Name!;

    [HttpGet, Authorize("bookings")]
    public Task<ReservationDto[]> List() => service.ListReservations();

    [HttpPost, Authorize("bookings")]
    public Task<ReservationDto> Create([FromBody] ReservationInput input) =>
        service.CreateReservation(Actor, input);

    [HttpPut("{id:int}"), Authorize("bookings")]
    public Task<ReservationDto> Update(int id, [FromBody] ReservationInput input) =>
        service.UpdateReservation(Actor, id, input);
}

