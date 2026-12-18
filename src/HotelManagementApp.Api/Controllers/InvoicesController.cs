using HotelManagementApp.BUS;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelManagementApp.Api.Controllers;

[ApiController]
[Route("api/invoices")]
public sealed class InvoicesController(InvoiceService service) : ControllerBase
{
    private string Actor => User.Identity!.Name!;

    [HttpGet, Authorize("invoices")]
    public Task<InvoiceSummaryDto[]> List() => service.List();

    [HttpGet("{id:int}"), Authorize("invoices")]
    public async Task<IActionResult> Get(int id)
    {
        var invoice = await service.Get(id);
        return invoice is null ? NotFound() : Ok(invoice);
    }

    [HttpPost("preview"), Authorize("invoices")]
    public Task<InvoiceCalculation> Preview([FromBody] InvoicePreviewInput input) =>
        service.Preview(input);

    [HttpPost, Authorize("invoices")]
    public Task<InvoiceDetailDto> Create([FromBody] InvoiceCreateInput input) =>
        service.Create(Actor, input);
}

