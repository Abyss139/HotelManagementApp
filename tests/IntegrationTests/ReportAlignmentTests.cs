using System.Net;
using System.Net.Http.Json;
using HotelManagementApp.BUS;
using HotelManagementApp.DAL;
using HotelManagementApp.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using static IntegrationTests.ReliabilityFixture;

namespace IntegrationTests;

public sealed partial class ReliabilityTests
{
    [SqlFact]
    public async Task ReservationWithoutTypeReusesTheActualGuest()
    {
        var g = await Post<GuestDto>(f.A, "guests", Guest() with { GuestTypeId = 2 });
        var input = Booking((await f.Room()).MaPhong) with { Guest = new(g.Name, g.Document, g.Phone) };
        var saved = await Post<ReservationDto>(f.B, "reservations", input);
        Assert.Equal(g.Id, saved.CustomerId);
        Assert.Equal(g.Version, saved.Guest.Version);
    }

    [SqlTheory]
    [InlineData("booking")]
    [InlineData("stay")]
    [InlineData("excel")]
    public async Task StaleDeskFormCannotOverwriteProfile(string path)
    {
        var room = await f.Room();
        var guest = await Post<GuestDto>(f.A, "guests", Guest());
        var form = Stay(room.MaPhong) with
        {
            Guests = [new("Tên cũ", 1, guest.Document, guest.Phone, "Địa chỉ cũ")]
        };
        await using var db = f.Context();
        if (path == "excel")
        {
            var store = new FrontDeskStore(db);
            ExcelStayRow[] rows = [new(2, room.TenPhong, Today.ToString("yyyy-MM-dd"), null,
                "Tên cũ", "Nội địa", guest.Document, guest.Phone, "Địa chỉ cũ")];
            await Assert.ThrowsAsync<ConflictError>(() => store.CommitExcel("desk_b", rows, Today));
        }
        else
        {
            var response = path == "stay" ? await f.B.PostAsJsonAsync("/api/stays", form)
                : await f.B.PostAsJsonAsync("/api/reservations", Booking(room.MaPhong) with
                    { Guest = new("Tên cũ", guest.Document, guest.Phone) });
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        }
        var current = await db.Set<KhachHang>().AsNoTracking().SingleAsync(g => g.MaKhachHang == guest.Id);
        Assert.Equal(guest.Name, current.HoTen);
        Assert.Equal(guest.Address, current.DiaChi);
        Assert.False(await db.Set<PhieuThue>().AnyAsync(s => s.MaPhong == room.MaPhong));
        Assert.False(await db.Set<PhieuDatPhong>().AnyAsync(s => s.MaPhong == room.MaPhong));
    }

    [SqlFact]
    public async Task LimitChangedAfterValidationIsEnforcedByEveryWrite()
    {
        var room = await f.Room();
        var booking = Booking(room.MaPhong, 3, 5);
        var saved = await Post<ReservationDto>(f.A, "reservations", booking);
        await using var db = f.Context();
        var store = new FrontDeskStore(db);
        var old = await store.MaxGuestsPerRoom();
        var input = Stay(room.MaPhong) with { Guests = [Stay(1).Guests[0], Stay(1).Guests[0]] };
        var rows = input.Guests.Select((g, i) => new ExcelStayRow(i + 2, room.TenPhong,
            Today.ToString("yyyy-MM-dd"), Today.AddDays(2).ToString("yyyy-MM-dd"),
            g.Name, "Nội địa", g.Document, g.Phone, g.Address)).ToArray();
        Assert.True((await store.PreviewExcel(rows, Today)).Valid);
        try
        {
            await db.Database.ExecuteSqlRawAsync("UPDATE THAMSO SET GiaTri=1 WHERE TenThamSo='SoKhachToiDa'");
            Assert.Equal(1, await f.B.GetFromJsonAsync<int>("/api/rooms/guest-limit"));
            await Assert.ThrowsAsync<ConflictError>(() => store.CheckIn("desk_a", input, Today));
            await Assert.ThrowsAsync<ConflictError>(() => store.CreateReservation("desk_a", Booking(room.MaPhong) with { Count = 2 }, Today));
            await Assert.ThrowsAsync<ConflictError>(() => store.UpdateReservation("desk_a", saved.Id, booking with { Count = 2 }, Today));
            await Assert.ThrowsAsync<ValidationError>(() => store.CommitExcel("desk_a", rows, Today));
            Assert.False(await db.Set<PhieuThue>().AnyAsync(s => s.MaPhong == room.MaPhong));
        }
        finally
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE THAMSO SET GiaTri={old} WHERE TenThamSo='SoKhachToiDa'");
        }
    }

    [SqlFact]
    public async Task CannotRetireRoomTypeAndCreateBookingAtTheSameTime()
    {
        var type = await Post<RoomTypeDto>(f.Admin, "rules/room-types", new RoomTypeInput(Key(), 100000));
        var room = await f.Room();
        await using var db = f.Context();
        await db.Set<Phong>().Where(r => r.MaPhong == room.MaPhong)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.MaLoaiPhong, type.Id));
        var booking = f.A.PostAsJsonAsync("/api/reservations", Booking(room.MaPhong));
        var retirement = f.Admin.PutAsJsonAsync("/api/rules/room-types/" + type.Id,
            new RoomTypeInput(type.Name, type.Price, RulesService.RoomTypeInactive));
        var results = await Task.WhenAll(booking, retirement).WaitAsync(TimeSpan.FromSeconds(30));
        Assert.Single(results, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Single(results, r => r.StatusCode == HttpStatusCode.BadRequest);
        var hasReservation = await db.Set<PhieuDatPhong>().AnyAsync(b => b.MaPhong == room.MaPhong);
        var active = await db.Set<LoaiPhong>().AnyAsync(t =>
            t.MaLoaiPhong == type.Id && t.TrangThai == RulesService.RoomTypeActive);
        Assert.Equal(hasReservation, active);
    }

    [SqlFact]
    public async Task InactiveRoomTypeBlocksManualAndExcelCheckInAndBooking()
    {
        var type = await Post<RoomTypeDto>(f.Admin, "rules/room-types", new RoomTypeInput(Key(), 100000));
        var room = await f.Room();
        await using var db = f.Context();
        await db.Set<Phong>().Where(r => r.MaPhong == room.MaPhong).ExecuteUpdateAsync(s => s.SetProperty(r => r.MaLoaiPhong, type.Id));
        (await f.Admin.PutAsJsonAsync("/api/rules/room-types/" + type.Id,
            new RoomTypeInput(type.Name, type.Price, RulesService.RoomTypeInactive))).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.BadRequest, (await f.A.PostAsJsonAsync("/api/reservations", Booking(room.MaPhong))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await f.A.PostAsJsonAsync("/api/stays", Stay(room.MaPhong))).StatusCode);
        var store = new FrontDeskStore(db);
        ExcelStayRow[] rows = [new(2, room.TenPhong, Today.ToString("yyyy-MM-dd"), null,
            "Khách", "Nội địa", Guest().Document, "0900000000", "Huế")];
        Assert.Contains((await store.PreviewExcel(rows, Today)).Errors, x => x.Message.Contains("ngừng áp dụng"));
        await Assert.ThrowsAsync<ValidationError>(() => store.CommitExcel("desk_a", rows, Today));
    }

    [SqlFact]
    public async Task InactiveGuestTypeCannotBeReusedOnNewStay()
    {
        var type = await Post<GuestTypeDto>(f.Admin, "rules/guest-types", new GuestTypeInput(Key(), 1));
        var g = await Post<GuestDto>(f.A, "guests", Guest() with { GuestTypeId = type.Id });
        (await f.Admin.PutAsJsonAsync("/api/rules/guest-types/" + type.Id,
            new GuestTypeInput(type.Name, 1, RulesService.GuestTypeInactive))).EnsureSuccessStatusCode();
        var stay = Stay((await f.Room()).MaPhong) with { Guests = [new(g.Name, type.Id, g.Document, g.Phone, g.Address!)] };
        Assert.Equal(HttpStatusCode.BadRequest, (await f.B.PostAsJsonAsync("/api/stays", stay)).StatusCode);
    }

    [SqlFact]
    public async Task NewSchedulePreservesPriceAlreadyInEffect()
    {
        await using var db = f.Context();
        var rules = new RulesStore(db);
        var type = await rules.CreateRoomType("admin", new(Key(), 100000, null, 120000, Today), Today.AddDays(-1));
        var live = (await new RoomStore(db).RoomTypes()).Single(t => t.Id == type.Id);
        Assert.Equal(120000, live.Price);
        Assert.Null(live.NextDate);
        Assert.Equal(live, (await rules.GetRules(Today)).RoomTypes.Single(t => t.Id == type.Id));
        var result = await rules.UpdateRoomType("admin", type.Id, new(type.Name, live.Price, live.Status, 140000, Today.AddDays(2)), Today);
        Assert.Equal(Today, result.EffectiveDate);
        Assert.Equal(120000, result.Price);
        Assert.Equal(140000, result.NextPrice);
    }

    [SqlFact]
    public async Task FutureSurchargesCanBeRevisedButEffectiveRatesAreImmutable()
    {
        var date = Today.AddDays(7);
        var path = "/api/rules/surcharges/batch";
        var item = new SurchargeBatchItem(2, 35, date);
        await Post<SurchargeDto[]>(f.Admin, "rules/surcharges/batch", new[] { item });
        Assert.Equal(HttpStatusCode.NoContent, (await f.Admin.PostAsJsonAsync(path, new[] { item })).StatusCode);
        var revised = item with { RatePercent = 42 };
        await Post<SurchargeDto[]>(f.Admin, "rules/surcharges/batch", new[] { revised });
        var today = item with { EffectiveDate = Today };
        await Post<SurchargeDto[]>(f.Admin, "rules/surcharges/batch", new[] { today });
        Assert.Equal(HttpStatusCode.BadRequest, (await f.Admin.PostAsJsonAsync(path,
            new[] { item, today with { RatePercent = 50 } })).StatusCode);
        var rules = (await f.Admin.GetFromJsonAsync<RulesSnapshotDto>("/api/rules"))!.Surcharges.Where(x => x.GuestOrder == 2);
        Assert.Equal(42, rules.Single(x => x.EffectiveDate == date).RatePercent);
        Assert.Equal(Today, rules.Single(x => x.IsCurrent).EffectiveDate);
    }

    [SqlFact]
    public async Task UnchangedUpdatesLeaveNoAuditEvent()
    {
        var g = await Post<GuestDto>(f.A, "guests", Guest());
        var service = await f.Service();
        var rules = (await f.Admin.GetFromJsonAsync<RulesSnapshotDto>("/api/rules"))!;
        var room = rules.RoomTypes.First();
        var type = rules.GuestTypes.First();
        await using var db = f.Context();
        var count = await db.Set<NhatKy>().CountAsync();
        async Task Unchanged(HttpClient client, string path, object payload) =>
            Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync("/api/" + path, payload)).StatusCode);
        await Unchanged(f.A, "guests/" + g.Id, new GuestInput(g.Name, g.GuestTypeId, g.Document, g.Phone, g.Address, g.Version));
        await Unchanged(f.Admin, "services/" + service.Id, new ServiceInput(service.Name, service.Unit, service.Price, service.Status));
        await Unchanged(f.Admin, "rules/max-guests", new MaxGuestsInput(rules.MaxGuestsPerRoom));
        await Unchanged(f.Admin, "rules/guest-types/" + type.Id, new GuestTypeInput(type.Name, type.Coefficient, type.Status));
        await Unchanged(f.Admin, "rules/room-types/" + room.Id, new RoomTypeInput(room.Name, room.Price, room.Status, room.NextPrice, room.NextDate));
        Assert.Equal(count, await db.Set<NhatKy>().CountAsync());
    }

    [SqlFact]
    public async Task GuestEndpointsCapPageSizeAtFifty()
    {
        Assert.Equal(50, (await f.A.GetFromJsonAsync<PagedResult<GuestDto>>("/api/guests?pageSize=100"))!.PageSize);
        Assert.Equal(50, (await f.A.GetFromJsonAsync<PagedResult<StayHistoryItem>>("/api/guests/history?pageSize=100"))!.PageSize);
    }

    [SqlFact]
    public async Task FutureReservationCannotBeCheckedInEarly()
    {
        var room = await f.Room();
        var booking = Booking(room.MaPhong, 2, 4);
        var saved = await Post<ReservationDto>(f.A, "reservations", booking);
        var attempt = await f.A.PostAsJsonAsync("/api/stays", Stay(room.MaPhong, saved.Id));
        Assert.Equal(HttpStatusCode.Conflict, attempt.StatusCode);
    }
}
