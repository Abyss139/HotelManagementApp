using System.Globalization;
using ClosedXML.Excel;
using HotelManagementApp.BUS;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelManagementApp.Api.Controllers;

[ApiController]
[Route("api/stays")]
public sealed class StaysController(FrontDeskService service, ServiceCatalogService services) : ControllerBase
{
    private string Actor => User.Identity!.Name!;

    public record CancelRequest(string Reason);

    [HttpPost("{id:int}/cancel"), Authorize("cancel_stay"), Authorize("stays")]
    public async Task<IActionResult> Cancel(int id, CancelRequest request)
    {
        await service.CancelStay(Actor, id, request.Reason);
        return NoContent();
    }

    [HttpGet, Authorize("stays")]
    public Task<StayDto[]> List() => service.ListStays();

    [HttpPost, Authorize("stays")]
    public Task<StayDto> CheckIn([FromBody] StayInput input) =>
        service.CheckIn(Actor, input);

    [HttpPut("{id:int}/services/{usageId:int}"), Authorize("usage")]
    public async Task<IActionResult> EditUsage(int id, int usageId, [FromBody] ServiceUsageInput input)
    {
        await services.ChangeUsage(Actor, id, usageId, input);
        return NoContent();
    }

    [HttpDelete("{id:int}/services/{usageId:int}"), Authorize("usage")]
    public async Task<IActionResult> DeleteUsage(int id, int usageId)
    {
        await services.ChangeUsage(Actor, id, usageId, null);
        return NoContent();
    }

    [HttpGet("{id:int}/services"), Authorize("usage")]
    public Task<ServiceUsageDto[]> ListServices(int id) =>
        services.ListStayServices(id);

    [HttpPost("{id:int}/services"), Authorize("usage")]
    public Task<ServiceUsageDto> RecordService(int id, [FromBody] ServiceUsageInput input) =>
        services.RecordUsage(Actor, id, input);

    [HttpGet("import/template"), Authorize("import")]
    public IActionResult Template()
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Nhận phòng");
        string[] headers =
        [
            "Số phòng",
            "Ngày bắt đầu",
            "Ngày trả dự kiến",
            "Họ tên",
            "Loại khách",
            "CCCD / Hộ chiếu",
            "Điện thoại",
            "Địa chỉ"
        ];
        for (var i = 0; i < headers.Length; i++)
        {
            ws.Cell(1, i + 1).Value = headers[i];
            ws.Cell(1, i + 1).Style.Font.Bold = true;
        }

        // Format CCCD & Phone columns as text so leading zeros are preserved
        ws.Column(6).Style.NumberFormat.Format = "@";
        ws.Column(7).Style.NumberFormat.Format = "@";

        var today = RoomService.TodayVietnam();
        ws.Cell(2, 1).Value = "101";
        ws.Cell(2, 2).Value = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        ws.Cell(2, 3).Value = today.AddDays(2).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        ws.Cell(2, 4).Value = "Nguyễn Minh Anh";
        ws.Cell(2, 5).Value = "Nội địa";
        ws.Cell(2, 6).SetValue("079099000101");
        ws.Cell(2, 7).SetValue("0901234567");
        ws.Cell(2, 8).Value = "Đà Nẵng";
        ws.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(
            ms.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "MauNhapPhieuThue.xlsx");
    }

    [HttpPost("import/preview"), Authorize("import")]
    public async Task<ExcelImportPreview> PreviewExcel(IFormFile? file)
    {
        var rows = ReadExcel(file);
        return await service.PreviewExcel(rows);
    }

    [HttpPost("import/commit"), Authorize("import")]
    public async Task<StayDto[]> CommitExcel(IFormFile? file)
    {
        var rows = ReadExcel(file);
        return await service.CommitExcel(Actor, rows);
    }

    private static ExcelStayRow[] ReadExcel(IFormFile? file)
    {
        if (file is null || file.Length == 0)
            throw new ValidationError("Vui lòng chọn tệp Excel (.xlsx).");
        if (!file.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            throw new ValidationError("Chỉ hỗ trợ tệp Excel định dạng .xlsx.");

        using var stream = file.OpenReadStream();
        XLWorkbook wb;
        try
        {
            wb = new XLWorkbook(stream);
        }
        catch
        {
            throw new ValidationError("Không thể đọc tệp Excel. Hãy kiểm tra định dạng .xlsx.");
        }

        using (wb)
        {
            var ws = wb.Worksheets.FirstOrDefault()
                ?? throw new ValidationError("Tệp Excel không có trang tính nào.");

            var lastRow = ws.LastRowUsed()?.RowNumber() ?? 1;
            var rows = new List<ExcelStayRow>();

            for (var r = 2; r <= lastRow; r++)
            {
                var room = CellString(ws.Cell(r, 1));
                var start = CellDateString(ws.Cell(r, 2));
                var end = CellDateString(ws.Cell(r, 3));
                var name = CellString(ws.Cell(r, 4));
                var type = CellString(ws.Cell(r, 5));
                var doc = CellString(ws.Cell(r, 6));
                var phone = CellString(ws.Cell(r, 7));
                var address = CellString(ws.Cell(r, 8));

                if (string.IsNullOrWhiteSpace(room)
                    && string.IsNullOrWhiteSpace(start)
                    && string.IsNullOrWhiteSpace(name)
                    && string.IsNullOrWhiteSpace(doc))
                    continue;

                rows.Add(new ExcelStayRow(r, room, start, string.IsNullOrWhiteSpace(end) ? null : end, name, type, doc, phone, address));
            }

            if (rows.Count == 0)
                throw new ValidationError("Tệp Excel không có dòng dữ liệu nào.");

            return [.. rows];
        }
    }

    private static string CellString(IXLCell cell)
    {
        if (cell.IsEmpty()) return "";
        if (cell.DataType == XLDataType.Text) return cell.GetString().Trim();
        return cell.GetFormattedString().Trim();
    }

    private static string CellDateString(IXLCell cell)
    {
        if (cell.IsEmpty()) return "";
        if (cell.DataType == XLDataType.DateTime)
            return cell.GetDateTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return cell.GetFormattedString().Trim();
    }
}

