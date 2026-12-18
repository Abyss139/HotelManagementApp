using HotelManagementApp.BUS;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelManagementApp.Api.Controllers;

[ApiController]
[Route("api/services")]
public sealed class ServicesController(ServiceCatalogService service) : ControllerBase
{
    private string Actor => User.Identity!.Name!;

    [HttpGet, Authorize("services_read")]
    public Task<ServiceDto[]> List([FromQuery] bool activeOnly = false) =>
        service.List(activeOnly);

    [HttpPost, Authorize("services")]
    public Task<ServiceDto> Create([FromBody] ServiceInput input) =>
        service.Create(Actor, input);

    [HttpPut("{id:int}"), Authorize("services")]
    public Task<ServiceDto> Update(int id, [FromBody] ServiceInput input) =>
        service.Update(Actor, id, input);
}

