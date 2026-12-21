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
    private async Task<HttpStatusCode[]> Race(int count, Func<HttpClient, int, Task<HttpResponseMessage>> send)
    {
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var requests = Enumerable.Range(0, count).Select(async i =>
        {
            await start.Task;
            using var response = await send(i % 2 == 0 ? f.A : f.B, i);
            return response.StatusCode;
        }).ToArray();
        start.SetResult();
        return await Task.WhenAll(requests).WaitAsync(TimeSpan.FromSeconds(90));
    }

    private static void OneWinner(HttpStatusCode[] results)
    {
        Assert.Single(results, code => code == HttpStatusCode.OK);
        Assert.All(results.Where(code => code != HttpStatusCode.OK), code => Assert.Equal(HttpStatusCode.Conflict, code));
    }

    [SqlTheory]
    [InlineData(0, 2, 0, 2, 1)]
    [InlineData(1, 3, 2, 5, 1)]
    [InlineData(2, 5, 1, 6, 1)]
    [InlineData(1, 4, 1, 2, 1)]
    [InlineData(0, 2, 2, 3, 2)]
    [InlineData(4, 5, 1, 2, 2)]
    public async Task BookingIntervals(int startA, int endA, int startB, int endB, int expected)
    {
        var room = await f.Room();
        var input = new[] { Booking(room.MaPhong, startA, endA), Booking(room.MaPhong, startB, endB) };
        var results = await Race(2, (c, i) => c.PostAsJsonAsync("/api/reservations", input[i]));
        if (expected == 1) OneWinner(results);
        else Assert.All(results, code => Assert.Equal(HttpStatusCode.OK, code));
        await using var db = f.Context();
        Assert.Equal(expected, await db.Set<PhieuDatPhong>().CountAsync(b => b.MaPhong == room.MaPhong));
        var documents = input.Select(x => x.Guest.Document).ToArray();
        Assert.Equal(expected, await db.Set<KhachHang>().CountAsync(g => documents.Contains(g.CCCD)));
        var actors = await db.Set<NhatKy>().Where(n => n.DoiTuong.EndsWith(room.TenPhong))
            .Select(n => n.TenDangNhap).ToListAsync();
        Assert.Equal(expected, actors.Count);
        for (int i = 0; i < 2; i++)
            Assert.Equal(results[i] == HttpStatusCode.OK, actors.Contains(i == 0 ? "desk_a" : "desk_b"));
    }

    [SqlFact]
    public async Task WalkInVersusReservation()
    {
        var id = (await f.Room()).MaPhong;
        OneWinner(await Race(2, (c, i) => i == 0 ? c.PostAsJsonAsync("/api/stays", Stay(id))
            : c.PostAsJsonAsync("/api/reservations", Booking(id))));
        await using var db = f.Context();
        Assert.Equal(1, await db.Set<PhieuDatPhong>().CountAsync(x => x.MaPhong == id)
            + await db.Set<PhieuThue>().CountAsync(x => x.MaPhong == id));
    }

    [SqlFact]
    public async Task TwoDesksReceiveSameDeposit()
    {
        var id = (await f.Room()).MaPhong;
        var b = await Post<ReservationDto>(f.A, "reservations", Booking(id) with { Deposit = 80000 });
        OneWinner(await Race(2, (c, _) => c.PostAsJsonAsync("/api/stays", Stay(id, b.Id))));
        var stays = await f.A.GetFromJsonAsync<StayDto[]>("/api/stays");
        Assert.Equal(80000m, Assert.Single(stays!, s => s.ReservationId == b.Id).Deposit);
    }

    [SqlTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OppositeRoomMoves(bool overlap)
    {
        var a = (await f.Room()).MaPhong;
        var b = (await f.Room()).MaPhong;
        var first = Booking(a);
        var second = overlap ? Booking(b) : Booking(b, 3, 5);
        var one = await Post<ReservationDto>(f.A, "reservations", first);
        var two = await Post<ReservationDto>(f.B, "reservations", second);
        var results = await Race(2, (c, i) => i == 0
            ? c.PutAsJsonAsync($"/api/reservations/{one.Id}", first with { RoomId = b })
            : c.PutAsJsonAsync($"/api/reservations/{two.Id}", second with { RoomId = a }));
        Assert.All(results, code => Assert.Equal(overlap ? HttpStatusCode.Conflict : HttpStatusCode.OK, code));
        await using var db = f.Context();
        Assert.Equal(overlap ? a : b, (await db.Set<PhieuDatPhong>().FindAsync(one.Id))!.MaPhong);
        Assert.Equal(overlap ? b : a, (await db.Set<PhieuDatPhong>().FindAsync(two.Id))!.MaPhong);
    }

    [SqlFact]
    public async Task DuplicateGuestCreationWritesOneRow()
    {
        var guest = Guest();
        var results = await Race(2, (c, _) => c.PostAsJsonAsync("/api/guests", guest));
        Assert.Single(results, x => x == HttpStatusCode.OK);
        Assert.Single(results, x => x is HttpStatusCode.BadRequest or HttpStatusCode.Conflict);
        await using var db = f.Context();
        Assert.Single(await db.Set<KhachHang>().Where(g => g.CCCD == guest.Document).ToListAsync());
    }

    [SqlFact]
    public async Task StaleGuestEditCannotOverwriteWinner()
    {
        var input = Guest();
        var before = await Post<GuestDto>(f.A, "guests", input);
        var results = await Race(2, (c, i) => c.PutAsJsonAsync($"/api/guests/{before.Id}",
            input with { Name = $"User {i}", Version = before.Version }));
        OneWinner(results);
        await using var db = f.Context();
        var winner = Array.IndexOf(results, HttpStatusCode.OK);
        Assert.Equal($"User {winner}", (await db.Set<KhachHang>().FindAsync(before.Id))!.HoTen);
        Assert.Equal(1, await db.Set<NhatKy>().CountAsync(n => n.ThaoTac == "Cập nhật hồ sơ khách hàng" && n.DoiTuong == before.Code));
    }

    [SqlFact]
    public async Task CheckoutRejectsStalePayerMixedGuestsAndWrongDayWithoutClosingStays()
    {
        var a = await f.Occupied();
        var b = await f.Occupied();
        var input = new InvoiceCreateInput([a.Id], a.Guests[0].Name, a.Guests[0].Address, Today, a.Price);
        async Task<HttpStatusCode> Submit(InvoiceCreateInput payload)
        {
            using var response = await f.A.PostAsJsonAsync("/api/invoices", payload);
            return response.StatusCode;
        }

        Assert.Equal(HttpStatusCode.Conflict, await Submit(input with { PayerName = "Sai khách" }));
        Assert.Equal(HttpStatusCode.Conflict, await Submit(input with { PayerAddress = "Sai địa chỉ" }));
        Assert.Equal(HttpStatusCode.Conflict, await Submit(input with { PaymentDate = Today.AddDays(-1) }));
        Assert.Equal(HttpStatusCode.Conflict, await Submit(input with { PaymentDate = Today.AddDays(1) }));
        Assert.Equal(HttpStatusCode.BadRequest, await Submit(input with { StayIds = [a.Id, b.Id], ExpectedTotal = a.Price + b.Price }));
        await using var db = f.Context();
        Assert.False(await db.Set<ChiTietHoaDon>().AnyAsync(d => d.MaPhieuThue == a.Id || d.MaPhieuThue == b.Id));
        Assert.Equal(HttpStatusCode.OK, await Submit(input));
        Assert.Equal(HttpStatusCode.OK, await Submit(input with { StayIds = [b.Id], ExpectedTotal = b.Price }));
    }

    [SqlFact]
    public async Task ServiceRacingCheckoutCannotBeBilledIncorrectly()
    {
        var stay = await f.Occupied();
        var service = await f.Service();
        var results = await Race(2, (c, i) => i == 0
            ? c.PostAsJsonAsync($"/api/stays/{stay.Id}/services", new ServiceUsageInput(service.Id, 1))
            : c.PostAsJsonAsync("/api/invoices", new InvoiceCreateInput([stay.Id], stay.Guests[0].Name, stay.Guests[0].Address, Today, stay.Price)));
        OneWinner(results);
        await using var db = f.Context();
        Assert.Equal(results[0] == HttpStatusCode.OK, await db.Set<SuDungDichVu>().AnyAsync(x => x.MaPhieuThue == stay.Id));
        Assert.Equal(results[1] == HttpStatusCode.OK, await db.Set<ChiTietHoaDon>().AnyAsync(x => x.MaPhieuThue == stay.Id));
    }

    [SqlFact]
    public async Task CheckoutLocksStayIdsInCanonicalOrder()
    {
        int a = (await f.Occupied()).Id, b = (await f.Occupied()).Id;
        OneWinner(await Race(2, (c, i) => c.PostAsJsonAsync("/api/invoices",
            new InvoiceCreateInput(i == 0 ? [a,b] : [b,a], "Test", null, IsOrganization: true))));
        await using var db = f.Context();
        var lines = await db.Set<ChiTietHoaDon>().Where(x => x.MaPhieuThue == a || x.MaPhieuThue == b).ToListAsync();
        Assert.Equal(2, lines.Count);
        Assert.Single(lines.Select(x => x.MaHoaDon).Distinct());
    }

    [SqlFact]
    public async Task TwoServicesPreserveBothAmounts()
    {
        var stay = await f.Occupied();
        var service = await f.Service();
        var results = await Race(2, (c, i) => c.PostAsJsonAsync($"/api/stays/{stay.Id}/services", new ServiceUsageInput(service.Id, i+1)));
        Assert.All(results, x => Assert.Equal(HttpStatusCode.OK, x));
        await using var db = f.Context();
        Assert.Equal(service.Price * 3, await db.Set<SuDungDichVu>().Where(x => x.MaPhieuThue == stay.Id).SumAsync(x => x.ThanhTien));
    }

    [SqlTheory]
    [InlineData(10, "reservations")]
    [InlineData(50, "reservations")]
    [InlineData(100, "reservations")]
    [InlineData(10, "stays")]
    [InlineData(50, "stays")]
    public async Task BurstOnOneRoom(int count, string route)
    {
        var room = await f.Room();
        OneWinner(await Race(count, (c, _) => route == "stays"
            ? c.PostAsJsonAsync("/api/stays", Stay(room.MaPhong))
            : c.PostAsJsonAsync("/api/reservations", Booking(room.MaPhong))));
        await using var db = f.Context();
        Assert.Equal(1, await db.Set<NhatKy>().CountAsync(x => x.DoiTuong.EndsWith(room.TenPhong)));
        Assert.Equal(1, await db.Set<PhieuDatPhong>().CountAsync(x => x.MaPhong == room.MaPhong)
            + await db.Set<PhieuThue>().CountAsync(x => x.MaPhong == room.MaPhong));
    }

    [SqlTheory]
    [InlineData("rooms", 50)]
    [InlineData("guests?pageSize=2", 25)]
    [InlineData("reservations", 30)]
    public async Task ReadBurst(string path, int count)
    {
        await f.Room();
        var results = await Race(count, (c, _) => c.GetAsync("/api/" + path));
        Assert.All(results, code => Assert.Equal(HttpStatusCode.OK, code));
    }
}
