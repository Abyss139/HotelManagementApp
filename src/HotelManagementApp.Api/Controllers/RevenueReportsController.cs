using HotelManagementApp.BUS;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelManagementApp.Api.Controllers;

[ApiController]
[Route("api/revenue-reports")]
[Authorize("reports")]
public sealed class RevenueReportsController(ReportService service) : ControllerBase
{
    private string Actor => User.Identity!.Name!;

    [HttpGet("services")]
    public Task<ServiceRevenue[]> Services(int month, int year) => service.ServiceTotals(month, year);

    [HttpGet]
    public Task<RevenueReportSummaryDto[]> List() => service.List();

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var report = await service.Get(id);
        return report is null ? NotFound() : Ok(report);
    }

    [HttpPost]
    public Task<RevenueReportDto> Generate([FromBody] RevenueReportInput input) =>
        service.Generate(Actor, input);
}

