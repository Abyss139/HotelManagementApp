using HotelManagementApp.BUS;
using Microsoft.AspNetCore.Mvc;

namespace HotelManagementApp.Api.Controllers;

[ApiController]
[Route("api/rooms")]
public class RoomsController(RoomSearch search) : ControllerBase
{
    [HttpGet]
    public IEnumerable<Room> Get([FromQuery] string? type) => search.Find(type);
}
