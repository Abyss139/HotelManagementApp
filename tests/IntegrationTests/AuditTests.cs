using System.Net;
using System.Net.Http.Json;
using HotelManagementApp.BUS;
using HotelManagementApp.DAL;
using HotelManagementApp.DAL.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using static IntegrationTests.ReliabilityFixture;

namespace IntegrationTests;

public sealed partial class ReliabilityTests
{
    [SqlTheory]
    [InlineData("booking", "Lập phiếu đặt phòng")]
    [InlineData("stay", "Nhận phòng trực tiếp")]
    [InlineData("guest", "Thêm hồ sơ khách hàng")]
    [InlineData("service", "Thêm dịch vụ")]
    [InlineData("usage", "Ghi nhận sử dụng dịch vụ")]
    [InlineData("checkout", "Lập hóa đơn thanh toán")]
    public async Task AuditIdentifiesActorTargetAndTime(string action, string label)
    {
        var before = DateTime.UtcNow.AddSeconds(-1);
        string target;
        string user = "desk_b";
        switch (action)
        {
            case "booking":
                var b = await Post<ReservationDto>(f.B, "reservations", Booking((await f.Room()).MaPhong));
                target = $"DP#{b.Id} · Phòng {b.Number}";
                break;
            case "stay":
                target = (await Post<StayDto>(f.B, "stays", Stay((await f.Room()).MaPhong))).Code + " ·";
                break;
            case "guest":
                target = (await Post<GuestDto>(f.B, "guests", Guest())).Code;
                break;
            case "service":
                user = "admin";
                target = (await f.Service()).Code + " (";
                break;
            case "usage":
                var stay = await f.Occupied();
                var service = await f.Service();
                await Post<ServiceUsageDto>(f.B, $"stays/{stay.Id}/services", new ServiceUsageInput(service.Id, 2));
                target = $"PT{stay.Id} · {service.Name} x2";
                break;
            case "checkout":
                var invoice = await Post<InvoiceDetailDto>(f.B, "invoices", new InvoiceCreateInput([(await f.Occupied()).Id], "Test", null, IsOrganization: true));
                target = $"HD{invoice.Id} ·";
                break;
            default: throw new ArgumentException(action);
        }
        var page = await f.Admin.GetFromJsonAsync<PagedResult<AuditEntry>>("/api/access/audit?page=1&pageSize=50");
        var item = Assert.Single(page!.Items, e => e.Action == label &&
            (action == "guest" ? e.Target == target : e.Target.StartsWith(target, StringComparison.Ordinal)));
        Assert.Equal(user, item.Username);
        Assert.InRange(item.Time, before, DateTime.UtcNow.AddSeconds(1));
    }

    [SqlFact]
    public async Task AuditOmitsSecretsAndGuestDocument()
    {
        var guest = Guest();
        var saved = await Post<GuestDto>(f.A, "guests", guest);
        await using var db = f.Context();
        var entries = await db.Set<NhatKy>().ToArrayAsync();
        Assert.Contains(entries, e => e.DoiTuong == saved.Code);
        var json = System.Text.Json.JsonSerializer.Serialize(entries);
        Assert.DoesNotContain(guest.Document, json);
        Assert.DoesNotContain(f.Password, json);
        foreach (var hash in await db.Set<NguoiDung>().Select(x => x.MatKhau).ToArrayAsync())
            Assert.DoesNotContain(hash, json);
    }

    [SqlTheory]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task EvenAdminCannotRewriteAuditByHttp(string verb)
    {
        await using var db = f.Context();
        var first = await db.Set<NhatKy>().AsNoTracking().OrderBy(x => x.MaNhatKy).FirstAsync();
        using var request = new HttpRequestMessage(new HttpMethod(verb), $"/api/access/audit/{first.MaNhatKy}")
            { Content = JsonContent.Create(new { target = "overwritten" }) };
        using var result = await f.Admin.SendAsync(request);
        Assert.Contains(result.StatusCode, new[] { HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed });
        Assert.Equal(first.DoiTuong, (await db.Set<NhatKy>().SingleAsync(x => x.MaNhatKy == first.MaNhatKy)).DoiTuong);
    }

    [SqlFact]
    public async Task AuditPagesAndFiltersByUsernameBeyondHundred()
    {
        await using var db = f.Context();
        string prefix = Key();
        for (int i = 0; i < 102; i++)
            db.Add(new NhatKy { TenDangNhap = i % 2 == 0 ? "admin" : "desk_a", ThaoTac = prefix, DoiTuong = $"{i}", ThoiGian = DateTime.UtcNow });
        await db.SaveChangesAsync();

        var page1 = await f.Admin.GetFromJsonAsync<PagedResult<AuditEntry>>("/api/access/audit?page=1&pageSize=20");
        Assert.NotNull(page1);
        Assert.Equal(20, page1!.Items.Length);
        Assert.True(page1.Total >= 102);

        var capped = await f.Admin.GetFromJsonAsync<PagedResult<AuditEntry>>("/api/access/audit?page=1&pageSize=100");
        Assert.Equal(50, capped!.PageSize);

        var lastExpected = await db.Set<NhatKy>().OrderByDescending(n => n.MaNhatKy).Skip(100).Take(20).Select(n => n.DoiTuong).ToArrayAsync();
        var page6 = await f.Admin.GetFromJsonAsync<PagedResult<AuditEntry>>("/api/access/audit?page=6&pageSize=20");
        Assert.Equal(lastExpected, page6!.Items.Select(r => r.Target));

        var filtered = await f.Admin.GetFromJsonAsync<PagedResult<AuditEntry>>("/api/access/audit?username=desk_a&page=1&pageSize=20");
        Assert.NotEmpty(filtered!.Items);
        Assert.All(filtered.Items, e => Assert.Contains("desk_a", e.Username, StringComparison.OrdinalIgnoreCase));
    }

    [SqlFact]
    public async Task MaximumServiceNameFitsAuditWithoutLosingReference()
    {
        var input = new ServiceInput(Key().PadRight(100, 'a'), "chai", 10000);
        var service = await Post<ServiceDto>(f.Admin, "services", input);
        Assert.Equal(input.Name, service.Name);
        await using var db = f.Context();
        var row = await db.Set<NhatKy>().SingleAsync(x => x.DoiTuong.StartsWith(service.Code + " ("));
        Assert.EndsWith("…", row.DoiTuong);
        Assert.True(row.DoiTuong.Length <= 100);
    }

    [SqlFact]
    public async Task InvalidBookingDoesNotLogSuccess()
    {
        var room = await f.Room();
        using var response = await f.A.PostAsJsonAsync("/api/reservations", Booking(room.MaPhong) with { Deposit = -1 });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await using var db = f.Context();
        Assert.False(await db.Set<NhatKy>().AnyAsync(x => x.DoiTuong.EndsWith(room.TenPhong)));
    }
}
