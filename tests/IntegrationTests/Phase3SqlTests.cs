using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ClosedXML.Excel;
using HotelManagementApp.BUS;
using HotelManagementApp.DAL;
using HotelManagementApp.DAL.Entities;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace IntegrationTests;

public sealed class Phase3SqlTests : IAsyncLifetime
{
    private const string AdminPassword = "AdminPassword!2026";
    private const string StaffPassword = "StaffPassword!2026";
    private string? _connectionString;
    private string? _dbName;
    private WebApplicationFactory<Program>? _factory;

    public async Task InitializeAsync()
    {
        _dbName = $"HotelPhase3Test_{Guid.NewGuid():N}";
        _connectionString = new SqlConnectionStringBuilder
        {
            DataSource = Environment.GetEnvironmentVariable("TEST_SQL_SERVER"),
            InitialCatalog = _dbName, IntegratedSecurity = true, TrustServerCertificate = true, ConnectTimeout = 10
        }.ConnectionString;
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:DefaultConnection", _connectionString);
            builder.UseSetting("Database:Initialize", "true");
            builder.UseSetting("Bootstrap:Password", AdminPassword);
        });

        // Trigger startup migration + bootstrap admin
        using var client = CreateClient();
        var health = await client.GetAsync("/api/health");
        health.EnsureSuccessStatusCode();

        // Setup director (role 2) and reception (role 3) accounts
        await LoginAndChangePassword(client, "admin", AdminPassword, AdminPassword + "1");
        await Login(client, "admin", AdminPassword + "1");
        await PostJson(client, "/api/access/accounts", new NewAccount("director", "Giám đốc", "0901000001", StaffPassword, [2]));
        await PostJson(client, "/api/access/accounts", new NewAccount("reception", "Lễ tân", "0901000002", StaffPassword, [3]));

        using var dirClient = CreateClient();
        await LoginAndChangePassword(dirClient, "director", StaffPassword, StaffPassword + "1");
        using var recClient = CreateClient();
        await LoginAndChangePassword(recClient, "reception", StaffPassword, StaffPassword + "1");
    }

    public async Task DisposeAsync()
    {
        if (_factory is not null)
            await _factory.DisposeAsync();

        if (_connectionString is not null && _dbName is not null)
        {
            var builder = new SqlConnectionStringBuilder(_connectionString) { InitialCatalog = "master" };
            await using var conn = new SqlConnection(builder.ConnectionString);
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = $"IF DB_ID(N'{_dbName}') IS NOT NULL BEGIN ALTER DATABASE [{_dbName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{_dbName}]; END";
            await cmd.ExecuteNonQueryAsync();
        }
    }

    [SqlFact]
    public async Task Phase3FullWorkflowAndConcurrencyOnSqlServer()
    {
        Assert.NotNull(_factory);

        using var director = CreateClient();
        await Login(director, "director", StaffPassword + "1");
        using var reception = CreateClient();
        await Login(reception, "reception", StaffPassword + "1");

        // --- 3.1 BM1: Batch room save + rollback on error + authorization ---
        var forbiddenBatch = await PostJson(reception, "/api/rooms/batch", new[] { new RoomBatchItem("999", 1, null) });
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenBatch.StatusCode);

        var batchRes = await PostJson(director, "/api/rooms/batch", new[]
        {
            new RoomBatchItem("101", 1, "Tầng 1 hướng phố"),
            new RoomBatchItem("102", 2, "Tầng 1"),
            new RoomBatchItem("103", 3, "VIP"),
            new RoomBatchItem("201", 1, null),
            new RoomBatchItem("202", 2, null)
        });
        batchRes.EnsureSuccessStatusCode();
        var createdRooms = await batchRes.Content.ReadFromJsonAsync<RoomItem[]>();
        Assert.NotNull(createdRooms);
        Assert.Equal(5, createdRooms.Length);

        // Batch containing valid room 104 + duplicate 101 must fail and rollback 104 completely
        var badBatch = await PostJson(director, "/api/rooms/batch", new[]
        {
            new RoomBatchItem("104", 1, null),
            new RoomBatchItem("101", 1, null)
        });
        Assert.Equal(HttpStatusCode.BadRequest, badBatch.StatusCode);

        // --- 3.2 BM3: EF Core room query & filters ---
        var allRooms = await reception.GetFromJsonAsync<RoomItem[]>("/api/rooms");
        Assert.NotNull(allRooms);
        Assert.Equal(5, allRooms.Length);
        Assert.DoesNotContain(allRooms, r => r.Number == "104");

        var filteredRooms = await reception.GetFromJsonAsync<RoomItem[]>("/api/rooms?type=B&minPrice=160000&maxPrice=180000");
        Assert.NotNull(filteredRooms);
        Assert.Equal(2, filteredRooms.Length);
        Assert.All(filteredRooms, r => Assert.Equal(170000m, r.Price));

        var room101 = allRooms.Single(r => r.Number == "101");
        var room102 = allRooms.Single(r => r.Number == "102");
        var room103 = allRooms.Single(r => r.Number == "103");
        var room201 = allRooms.Single(r => r.Number == "201");
        var room202 = allRooms.Single(r => r.Number == "202");

        // --- 3.3 BM10: Guest create & update preserving ID and leading zeros ---
        var createGuestRes = await PostJson(reception, "/api/guests",
            new GuestInput("Nguyễn Minh Anh", 1, "001099000101", "0901234567", "Đà Nẵng"));
        createGuestRes.EnsureSuccessStatusCode();
        var guest1 = (await createGuestRes.Content.ReadFromJsonAsync<GuestDto>())!;
        Assert.Equal("001099000101", guest1.Document);

        var updateGuestRes = await PutJson(reception, $"/api/guests/{guest1.Id}",
            new GuestInput("Nguyễn Minh Anh", 1, "001099000101", "0901234567", "TP. Hồ Chí Minh"));
        updateGuestRes.EnsureSuccessStatusCode();
        var updatedGuest = (await updateGuestRes.Content.ReadFromJsonAsync<GuestDto>())!;
        Assert.Equal(guest1.Id, updatedGuest.Id);
        Assert.Equal("TP. Hồ Chí Minh", updatedGuest.Address);

        // Duplicate CCCD rejected
        var dupGuest = await PostJson(reception, "/api/guests",
            new GuestInput("Khác", 1, "001099000101", "0909999999", "Hà Nội"));
        Assert.Equal(HttpStatusCode.BadRequest, dupGuest.StatusCode);

        // --- 3.5 & 3.6 QĐ7 + BM6: Schedule checks, back-to-back, edit self, block past/received ---
        var today = RoomService.TodayVietnam();
        var res1Resp = await PostJson(reception, "/api/reservations", new ReservationInput(
            room101.Id, today.AddDays(10), today.AddDays(12), 2, 50000, "Đặt trước",
            new("Nguyễn Minh Anh", "001099000101", "0901234567")));
        res1Resp.EnsureSuccessStatusCode();
        var res1 = (await res1Resp.Content.ReadFromJsonAsync<ReservationDto>())!;

        // Overlapping [11, 13) -> 409 Conflict
        var overlapResp = await PostJson(reception, "/api/reservations", new ReservationInput(
            room101.Id, today.AddDays(11), today.AddDays(13), 1, 0, null,
            new("Trần Gia Huy", "002099000202", "0902222222")));
        Assert.Equal(HttpStatusCode.Conflict, overlapResp.StatusCode);

        // Back-to-back [12, 14) -> 200 OK
        var backToBackResp = await PostJson(reception, "/api/reservations", new ReservationInput(
            room101.Id, today.AddDays(12), today.AddDays(14), 1, 0, "Liền kề",
            new("Trần Gia Huy", "002099000202", "0902222222")));
        backToBackResp.EnsureSuccessStatusCode();

        // Edit self -> 200 OK, preserves id & created
        var editResp = await PutJson(reception, $"/api/reservations/{res1.Id}", new ReservationInput(
            room101.Id, today.AddDays(10), today.AddDays(12), 2, 80000, "Đã cập nhật ghi chú",
            new("Nguyễn Minh Anh", "001099000101", "0901234567")));
        editResp.EnsureSuccessStatusCode();
        var editedRes1 = (await editResp.Content.ReadFromJsonAsync<ReservationDto>())!;
        Assert.Equal(res1.Id, editedRes1.Id);
        Assert.Equal(res1.Created, editedRes1.Created);
        Assert.Equal("Đã cập nhật ghi chú", editedRes1.Note);

        // --- 3.7 BM2: Direct check-in ---
        var directStayResp = await PostJson(reception, "/api/stays", new StayInput(
            room102.Id, today, today.AddDays(2), null,
            [
                new("Lê Thu Hà", 1, "003099000303", "0903333333", "Hà Nội"),
                new("John Smith", 2, "P99887766", "0904444444", "London")
            ]));
        directStayResp.EnsureSuccessStatusCode();
        var directStay = (await directStayResp.Content.ReadFromJsonAsync<StayDto>())!;
        Assert.Equal(170000m, directStay.Price);
        Assert.Equal(2, directStay.Guests.Length);

        // --- 3.8 BM6 -> BM2: Check-in from reservation, keep deposit, prevent double link ---
        var todayResResp = await PostJson(reception, "/api/reservations", new ReservationInput(
            room101.Id, today, today.AddDays(2), 2, 100000, "Nhận hôm nay",
            new("Nguyễn Minh Anh", "001099000101", "0901234567")));
        todayResResp.EnsureSuccessStatusCode();
        var todayRes = (await todayResResp.Content.ReadFromJsonAsync<ReservationDto>())!;

        var fromResStayResp = await PostJson(reception, "/api/stays", new StayInput(
            room101.Id, today, today.AddDays(2), todayRes.Id,
            [
                new("Nguyễn Minh Anh", 1, "001099000101", "0901234567", "TP. Hồ Chí Minh"),
                new("Trần Gia Huy", 1, "002099000202", "0902222222", "Đà Nẵng")
            ]));
        fromResStayResp.EnsureSuccessStatusCode();
        var fromResStay = (await fromResStayResp.Content.ReadFromJsonAsync<StayDto>())!;
        Assert.Equal(todayRes.Id, fromResStay.ReservationId);
        Assert.Equal(100000m, fromResStay.Deposit);
        Assert.Equal(150000m, fromResStay.Price);

        // Editing received reservation must be blocked
        var editReceived = await PutJson(reception, $"/api/reservations/{todayRes.Id}", new ReservationInput(
            room101.Id, today, today.AddDays(2), 2, 100000, "Không được sửa",
            new("Nguyễn Minh Anh", "001099000101", "0901234567")));
        Assert.Equal(HttpStatusCode.BadRequest, editReceived.StatusCode);

        // Reusing same reservationId must fail with 409
        var reuseRes = await PostJson(reception, "/api/stays", new StayInput(
            room101.Id, today, today.AddDays(2), todayRes.Id,
            [new("Nguyễn Minh Anh", 1, "001099000101", "0901234567", "HCM")]));
        Assert.Equal(HttpStatusCode.Conflict, reuseRes.StatusCode);

        // --- 3.4 BM7: Search guests & stay history with pagination ---
        var searchGuests = await reception.GetFromJsonAsync<PagedResult<GuestDto>>("/api/guests?q=001099000101&page=1&pageSize=5");
        Assert.NotNull(searchGuests);
        Assert.Equal(1, searchGuests.Total);
        Assert.Equal("101", searchGuests.Items[0].CurrentRoom);

        var history = await reception.GetFromJsonAsync<PagedResult<StayHistoryItem>>("/api/guests/history?q=001099000101&page=1&pageSize=5");
        Assert.NotNull(history);
        Assert.Equal(1, history.Total);
        Assert.Equal("101", history.Items[0].RoomNumber);
        Assert.Equal("Chưa thanh toán", history.Items[0].InvoiceStatus);

        // --- 3.9 BM2 Excel import: invalid batch rolls back, valid batch commits ---
        var tplResp = await reception.GetAsync("/api/stays/import/template");
        tplResp.EnsureSuccessStatusCode();
        Assert.Equal("MauNhapPhieuThue.xlsx", tplResp.Content.Headers.ContentDisposition?.FileNameStar);
        using (var template = new XLWorkbook(await tplResp.Content.ReadAsStreamAsync()))
            Assert.Equal("Nhận phòng", template.Worksheet(1).Name);
        var damaged = await PostExcel(reception, "/api/stays/import/preview", [1, 2, 3]);
        Assert.Equal(HttpStatusCode.BadRequest, damaged.StatusCode);

        // Invalid Excel: 4 guests in room 201 (exceeds max 3)
        var invalidExcel = BuildExcel([
            ("201", today.ToString("yyyy-MM-dd"), today.AddDays(2).ToString("yyyy-MM-dd"), "Khách 1", "Nội địa", "079000000001", "0911111111", "HCM"),
            ("201", today.ToString("yyyy-MM-dd"), today.AddDays(2).ToString("yyyy-MM-dd"), "Khách 2", "Nội địa", "079000000002", "0911111112", "HCM"),
            ("201", today.ToString("yyyy-MM-dd"), today.AddDays(2).ToString("yyyy-MM-dd"), "Khách 3", "Nội địa", "079000000003", "0911111113", "HCM"),
            ("201", today.ToString("yyyy-MM-dd"), today.AddDays(2).ToString("yyyy-MM-dd"), "Khách 4", "Nội địa", "079000000004", "0911111114", "HCM"),
            ("202", today.ToString("yyyy-MM-dd"), today.AddDays(2).ToString("yyyy-MM-dd"), "Khách 5", "Nội địa", "079000000005", "0911111115", "HCM")
        ]);
        var badPreviewResp = await PostExcel(reception, "/api/stays/import/preview", invalidExcel);
        badPreviewResp.EnsureSuccessStatusCode();
        var badPreview = (await badPreviewResp.Content.ReadFromJsonAsync<ExcelImportPreview>())!;
        Assert.False(badPreview.Valid);
        Assert.Contains(badPreview.Errors, e => e.Row == 5);

        var badCommitResp = await PostExcel(reception, "/api/stays/import/commit", invalidExcel);
        Assert.Equal(HttpStatusCode.BadRequest, badCommitResp.StatusCode);

        // Confirm neither 201 nor 202 was checked in
        var afterBadExcel = await reception.GetFromJsonAsync<RoomItem[]>("/api/rooms");
        Assert.Equal("available", afterBadExcel!.Single(r => r.Id == room201.Id).Now);
        Assert.Equal("available", afterBadExcel!.Single(r => r.Id == room202.Id).Now);

        // Valid Excel: 2 rooms (201 & 202)
        var validExcel = BuildExcel([
            ("201", today.ToString("yyyy-MM-dd"), today.AddDays(2).ToString("yyyy-MM-dd"), "Excel Khách 1", "Nội địa", "079000000011", "0912222221", "HCM"),
            ("202", today.ToString("yyyy-MM-dd"), today.AddDays(2).ToString("yyyy-MM-dd"), "Excel Khách 2", "Nước ngoài", "079000000012", "0912222222", "Tokyo")
        ]);
        var goodPreview = await (await PostExcel(reception, "/api/stays/import/preview", validExcel))
            .Content.ReadFromJsonAsync<ExcelImportPreview>();
        Assert.True(goodPreview!.Valid);
        Assert.Equal(2, goodPreview.Groups.Length);

        var goodCommitResp = await PostExcel(reception, "/api/stays/import/commit", validExcel);
        goodCommitResp.EnsureSuccessStatusCode();
        var importedStays = (await goodCommitResp.Content.ReadFromJsonAsync<StayDto[]>())!;
        Assert.Equal(2, importedStays.Length);

        // --- 3.10 Concurrency: Two simultaneous sessions competing for room 103 ---
        using var recA = CreateClient();
        await Login(recA, "reception", StaffPassword + "1");
        using var recB = CreateClient();
        await Login(recB, "reception", StaffPassword + "1");

        // Concurrent reservations on room 103 for [today+5, today+7)
        var concurrentRes = await Task.WhenAll(
            PostJson(recA, "/api/reservations", new ReservationInput(
                room103.Id, today.AddDays(5), today.AddDays(7), 1, 0, "Phiên A",
                new("Khách A", "088000000001", "0981111111"))),
            PostJson(recB, "/api/reservations", new ReservationInput(
                room103.Id, today.AddDays(5), today.AddDays(7), 1, 0, "Phiên B",
                new("Khách B", "088000000002", "0982222222"))));
        Assert.Equal(1, concurrentRes.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(1, concurrentRes.Count(r => r.StatusCode == HttpStatusCode.Conflict));

        // Concurrent check-ins on room 103 for today
        var concurrentStay = await Task.WhenAll(
            PostJson(recA, "/api/stays", new StayInput(
                room103.Id, today, today.AddDays(2), null,
                [new("Khách A", 1, "088000000001", "0981111111", "HCM")])),
            PostJson(recB, "/api/stays", new StayInput(
                room103.Id, today, today.AddDays(2), null,
                [new("Khách B", 1, "088000000002", "0982222222", "HCM")])));
        Assert.Equal(1, concurrentStay.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(1, concurrentStay.Count(r => r.StatusCode == HttpStatusCode.Conflict));

        // Verify DB has exactly 1 active stay for room 103
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelDbContext>();
        var stayCount103 = await db.Set<PhieuThue>().CountAsync(s => s.MaPhong == room103.Id && s.TinhTrang == "Đang thuê");
        Assert.Equal(1, stayCount103);

        // QĐ bảo mật: fresh role checks, malformed requests, two operators, atomic cancellation.
        var path = $"/api/stays/{fromResStay.Id}/cancel";
        var reason = new { reason = "Nhập nhầm phòng" };
        Assert.Equal(HttpStatusCode.Forbidden, (await PostJson(reception, path, reason)).StatusCode);
        using var manager = CreateClient();
        await Login(manager, "admin", AdminPassword + "1");
        foreach (var url in new[] { $"/api/rooms/{room101.Id}", "/api/rules/room-types/1" })
        {
            using var deletion = new HttpRequestMessage(HttpMethod.Delete, url);
            deletion.Headers.Add("X-Hotel-Request", "1");
            Assert.Contains((await director.SendAsync(deletion)).StatusCode,
                new[] { HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed, HttpStatusCode.Forbidden });
        }
        db.Add(new NhatKy { TenDangNhap = "admin", ThoiGian = DateTime.UtcNow,
            ThaoTac = "Lập báo cáo doanh thu tháng", DoiTuong = "BM5 · 01/2025 (0 đ)" });
        db.Add(new NhatKy { TenDangNhap = "admin", ThoiGian = DateTime.UtcNow,
            ThaoTac = "Thêm mức phụ thu QĐ6", DoiTuong = "Khách thứ 3" });
        await db.SaveChangesAsync();
        var log = await manager.GetFromJsonAsync<AuditEntry[]>("/api/access/audit");
        Assert.Contains(log!, e => e.Target == "Doanh thu tháng 01/2025 (0 đ)");
        Assert.Contains(log!, e => e.Action == "Thêm mức phụ thu");
        var rights = await db.Set<BangPhanQuyen>().Where(p => p.MaNhom == 3).Select(p => p.MaChucNang).ToArrayAsync();
        (await PutJson(manager, "/api/access/roles/3", rights.Append(15).ToArray())).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.BadRequest, (await reception.PostAsJsonAsync(path, reason)).StatusCode);
        foreach (var invalid in new[] { "  ", "a\nb", new string('a', 81) })
            Assert.Equal(HttpStatusCode.BadRequest, (await PostJson(reception, path, new { reason = invalid })).StatusCode);

        var attempts = await Task.WhenAll(PostJson(recA, path, reason), PostJson(recB, path, reason));
        Assert.Single(attempts, r => r.StatusCode == HttpStatusCode.NoContent);
        Assert.Single(attempts, r => r.StatusCode == HttpStatusCode.Conflict);
        Assert.False(await db.Set<PhieuThue>().AnyAsync(x => x.MaPhieuThue == fromResStay.Id));
        Assert.False(await db.Set<ChiTietPhieuThue>().AnyAsync(x => x.MaPhieuThue == fromResStay.Id));
        var restored = await db.Set<PhieuDatPhong>().SingleAsync(x => x.MaDatPhong == todayRes.Id);
        Assert.Equal("Chưa nhận phòng", restored.TrangThai);
        Assert.Equal(todayRes.Deposit, restored.TienDatCoc);
        Assert.Equal("Trống", (await db.Set<Phong>().SingleAsync(x => x.MaPhong == restored.MaPhong)).TinhTrang);
        var audit = await db.Set<NhatKy>().SingleAsync(x => x.ThaoTac == "Hủy phiếu thuê");
        Assert.Equal("reception", audit.TenDangNhap);
        Assert.Contains("MaKhachHang", audit.BanSaoPhieuThue);
        Assert.DoesNotContain("banSaoPhieuThue", await manager.GetStringAsync("/api/access/audit"), StringComparison.OrdinalIgnoreCase);
        (await PutJson(manager, "/api/access/roles/3", rights)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Forbidden, (await PostJson(recA, path, reason)).StatusCode);
    }

    private HttpClient CreateClient() =>
        _factory!.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

    private static async Task<HttpResponseMessage> PostJson(HttpClient client, string path, object body)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        req.Headers.Add("X-Hotel-Request", "1");
        return await client.SendAsync(req);
    }

    private static async Task<HttpResponseMessage> PutJson(HttpClient client, string path, object body)
    {
        using var req = new HttpRequestMessage(HttpMethod.Put, path) { Content = JsonContent.Create(body) };
        req.Headers.Add("X-Hotel-Request", "1");
        return await client.SendAsync(req);
    }

    private static async Task<HttpResponseMessage> PostExcel(HttpClient client, string path, byte[] xlsx)
    {
        using var form = new MultipartFormDataContent();
        var content = new ByteArrayContent(xlsx);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        form.Add(content, "file", "import.xlsx");
        using var req = new HttpRequestMessage(HttpMethod.Post, path) { Content = form };
        req.Headers.Add("X-Hotel-Request", "1");
        return await client.SendAsync(req);
    }

    private static async Task Login(HttpClient client, string username, string password)
    {
        var resp = await PostJson(client, "/api/session", new { username, password });
        resp.EnsureSuccessStatusCode();
    }

    private static async Task LoginAndChangePassword(HttpClient client, string username, string current, string next)
    {
        await Login(client, username, current);
        var resp = await PostJson(client, "/api/session/password", new { current, password = next });
        resp.EnsureSuccessStatusCode();
    }

    private static byte[] BuildExcel((string Room, string Start, string End, string Name, string Type, string Doc, string Phone, string Addr)[] rows)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Sheet1");
        ws.Cell(1, 1).Value = "Số phòng";
        ws.Cell(1, 2).Value = "Ngày bắt đầu";
        ws.Cell(1, 3).Value = "Ngày trả dự kiến";
        ws.Cell(1, 4).Value = "Họ tên";
        ws.Cell(1, 5).Value = "Loại khách";
        ws.Cell(1, 6).Value = "CCCD / Hộ chiếu";
        ws.Cell(1, 7).Value = "Điện thoại";
        ws.Cell(1, 8).Value = "Địa chỉ";
        for (var i = 0; i < rows.Length; i++)
        {
            var r = i + 2;
            ws.Cell(r, 1).SetValue(rows[i].Room);
            ws.Cell(r, 2).SetValue(rows[i].Start);
            ws.Cell(r, 3).SetValue(rows[i].End);
            ws.Cell(r, 4).SetValue(rows[i].Name);
            ws.Cell(r, 5).SetValue(rows[i].Type);
            ws.Cell(r, 6).SetValue(rows[i].Doc);
            ws.Cell(r, 7).SetValue(rows[i].Phone);
            ws.Cell(r, 8).SetValue(rows[i].Addr);
        }
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }
}
