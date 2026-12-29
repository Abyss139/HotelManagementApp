using System.Net;
using System.Net.Http.Json;
using HotelManagementApp.BUS;
using HotelManagementApp.DAL;
using HotelManagementApp.DAL.Entities;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IntegrationTests;

[Collection("SQL")]
public sealed class Phase4SqlTests : IAsyncLifetime
{
    private const string AdminPassword = "AdminPassword!2026";
    private const string StaffPassword = "StaffPassword!2026";
    private string? _connectionString;
    private string? _dbName;
    private WebApplicationFactory<Program>? _factory;

    public async Task InitializeAsync()
    {
        _dbName = $"HotelPhase4Test_{Guid.NewGuid():N}";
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

        using var client = CreateClient();
        (await client.GetAsync("/api/health")).EnsureSuccessStatusCode();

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
        if (_factory is not null) await _factory.DisposeAsync();
        if (_connectionString is not null && _dbName is not null)
        {
            ReliabilityFixture.DropOwnedDatabase(_connectionString, _dbName);
        }
    }

    [SqlFact]
    public async Task Phase4ServicesCheckoutConcurrencyReprintAndHistoryOnSqlServer()
    {
        Assert.NotNull(_factory);

        using var director = CreateClient();
        await Login(director, "director", StaffPassword + "1");
        using var reception = CreateClient();
        await Login(reception, "reception", StaffPassword + "1");

        // Create Room A (101) and Room B (102)
        var roomsResp = await PostJson(director, "/api/rooms/batch", new[]
        {
            new RoomBatchItem("101", 1, null),
            new RoomBatchItem("102", 2, null)
        });
        roomsResp.EnsureSuccessStatusCode();
        var rooms = (await roomsResp.Content.ReadFromJsonAsync<RoomItem[]>())!;
        var roomA = rooms.Single(r => r.Number == "101");
        var roomB = rooms.Single(r => r.Number == "102");

        // --- 4.1 BM8: Create, update, discontinue services ---
        var waterResp = await PostJson(reception, "/api/services", new ServiceInput("Nước suối", "Chai", 20000));
        waterResp.EnsureSuccessStatusCode();
        var water = (await waterResp.Content.ReadFromJsonAsync<ServiceDto>())!;

        var laundryResp = await PostJson(reception, "/api/services", new ServiceInput("Giặt ủi", "Lần", 30000));
        laundryResp.EnsureSuccessStatusCode();
        var laundry = (await laundryResp.Content.ReadFromJsonAsync<ServiceDto>())!;

        // Discontinue laundry
        var discResp = await PutJson(reception, $"/api/services/{laundry.Id}",
            new ServiceInput("Giặt ủi", "Lần", 30000, "Ngừng cung cấp"));
        discResp.EnsureSuccessStatusCode();

        var activeServices = await reception.GetFromJsonAsync<ServiceDto[]>("/api/services?activeOnly=true");
        Assert.Single(activeServices!);
        Assert.Equal("Nước suối", activeServices![0].Name);

        // --- Setup acceptance scenario: Room A (3 guests incl. 1 foreign, 2 days, deposit 100k, service 40k) + Room B (2 domestic, 1 day) ---
        var today = RoomService.TodayVietnam();
        var twoDaysAgo = today.AddDays(-2);

        // Create reservation for Room A with 100,000 deposit (seed reservation start = twoDaysAgo via DB after creation or create for today then check-in 2 days ago)
        var resAResp = await PostJson(reception, "/api/reservations", new ReservationInput(
            roomA.Id, today, today.AddDays(2), 3, 100000, "Cọc 100k",
            new("Khách A1", "001000000001", "0901000011")));
        resAResp.EnsureSuccessStatusCode();
        var resA = (await resAResp.Content.ReadFromJsonAsync<ReservationDto>())!;

        var stayAResp = await PostJson(reception, "/api/stays", new StayInput(
            roomA.Id, twoDaysAgo, today.AddDays(2), resA.Id,
            [
                new("Khách A1", 1, "001000000001", "0901000011", "HCM"),
                new("Khách A2", 1, "001000000002", "0901000012", "HCM"),
                new("Foreign Guest", 2, "P12345678", "0901000013", "Tokyo")
            ]));
        stayAResp.EnsureSuccessStatusCode();
        var stayA = (await stayAResp.Content.ReadFromJsonAsync<StayDto>())!;

        var stayBResp = await PostJson(reception, "/api/stays", new StayInput(
            roomB.Id, today, today.AddDays(1), null,
            [
                new("Khách B1", 1, "002000000001", "0902000011", "Hà Nội"),
                new("Khách B2", 1, "002000000002", "0902000012", "Hà Nội")
            ]));
        stayBResp.EnsureSuccessStatusCode();
        var stayB = (await stayBResp.Content.ReadFromJsonAsync<StayDto>())!;

        // --- 4.2 Record service usage on active stay; block discontinued service ---
        var badSvc = await PostJson(reception, $"/api/stays/{stayA.Id}/services", new ServiceUsageInput(laundry.Id, 1));
        Assert.Equal(HttpStatusCode.BadRequest, badSvc.StatusCode);

        var usageResp = await PostJson(reception, $"/api/stays/{stayA.Id}/services", new ServiceUsageInput(water.Id, 2));
        usageResp.EnsureSuccessStatusCode();
        var usage = (await usageResp.Content.ReadFromJsonAsync<ServiceUsageDto>())!;
        Assert.Equal(20000m, usage.UnitPrice);
        Assert.Equal(40000m, usage.Amount);

        // Changing service price later must NOT change already-recorded usage
        (await PutJson(reception, $"/api/services/{water.Id}",
            new ServiceInput("Nước suối", "Chai", 50000, "Đang cung cấp"))).EnsureSuccessStatusCode();

        // --- 4.3, 4.4, 4.5 Preview single Room A (502,500) and combined Room A + B (672,500) ---
        using var manager = CreateClient();
        await Login(manager, "admin", AdminPassword + "1");
        var grants = (await manager.GetFromJsonAsync<DirectoryData>("/api/access"))!.Permissions
            .Where(p => p.Roles.Contains(3) || p.Code == "cancel_stay").Select(p => p.Id).ToArray();
        (await PutJson(manager, "/api/access/roles/3", grants)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await PostJson(reception, $"/api/stays/{stayA.Id}/cancel",
            new { reason = "Đã dùng dịch vụ" })).StatusCode);

        var previewAResp = await PostJson(reception, "/api/invoices/preview", new InvoicePreviewInput([stayA.Id], today));
        previewAResp.EnsureSuccessStatusCode();
        var previewA = (await previewAResp.Content.ReadFromJsonAsync<InvoiceCalculation>())!;
        Assert.Equal(562500m, previewA.TotalRoomAmount);
        Assert.Equal(502500m, previewA.NetTotal);

        var previewBothResp = await PostJson(reception, "/api/invoices/preview", new InvoicePreviewInput([stayA.Id, stayB.Id], today));
        previewBothResp.EnsureSuccessStatusCode();
        var previewBoth = (await previewBothResp.Content.ReadFromJsonAsync<InvoiceCalculation>())!;
        Assert.Equal(732500m, previewBoth.TotalRoomAmount);
        Assert.Equal(40000m, previewBoth.TotalServiceAmount);
        Assert.Equal(100000m, previewBoth.TotalDepositAmount);
        Assert.Equal(672500m, previewBoth.NetTotal);

        // --- 4.6 Stale preview rejected (409); double-click concurrent checkout -> 1 OK + 1 Conflict (409) ---
        var staleCheckout = await PostJson(reception, "/api/invoices",
            new InvoiceCreateInput([stayA.Id, stayB.Id], "Công ty ABC", "Q1, TP.HCM", today, ExpectedTotal: 500000m, IsOrganization: true));
        Assert.Equal(HttpStatusCode.Conflict, staleCheckout.StatusCode);

        using var reception2 = CreateClient();
        await Login(reception2, "reception", StaffPassword + "1");

        var concurrentPay = await Task.WhenAll(
            PostJson(reception, "/api/invoices", new InvoiceCreateInput([stayA.Id, stayB.Id], "Công ty ABC", "Q1, TP.HCM", today, 672500m, IsOrganization: true)),
            PostJson(reception2, "/api/invoices", new InvoiceCreateInput([stayA.Id, stayB.Id], "Công ty ABC", "Q1, TP.HCM", today, 672500m, IsOrganization: true)));
        Assert.Equal(1, concurrentPay.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(1, concurrentPay.Count(r => r.StatusCode == HttpStatusCode.Conflict));

        var paidInvoice = (await concurrentPay.Single(r => r.StatusCode == HttpStatusCode.OK).Content.ReadFromJsonAsync<InvoiceDetailDto>())!;
        Assert.Equal(672500m, paidInvoice.Total);
        Assert.Equal(732500m, paidInvoice.RoomTotal);

        // Recording service on paid stay must fail with 409
        var svcAfterPay = await PostJson(reception, $"/api/stays/{stayA.Id}/services", new ServiceUsageInput(water.Id, 1));
        Assert.Equal(HttpStatusCode.Conflict, svcAfterPay.StatusCode);

        // A single invoice starts independent cleaning cycles for both rooms.
        Assert.Equal(HttpStatusCode.Conflict, (await PostJson(reception, $"/api/stays/{stayB.Id}/cancel",
            new { reason = "Đã trả phòng" })).StatusCode);
        foreach (var url in new[] { $"/api/invoices/{paidInvoice.Id}", $"/api/rooms/{roomA.Id}", "/api/rules/room-types/1" })
        {
            using var deletion = new HttpRequestMessage(HttpMethod.Delete, url);
            deletion.Headers.Add("X-Hotel-Request", "1");
            Assert.Contains((await manager.SendAsync(deletion)).StatusCode,
                new[] { HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed, HttpStatusCode.Forbidden });
        }
        var roomsAfter = await reception.GetFromJsonAsync<RoomItem[]>("/api/rooms");
        Assert.All(roomsAfter!, r => Assert.Equal("cleaning", r.Now));
        Assert.All(roomsAfter!, r => Assert.False(r.CleaningOverdue));
        using (var scope = _factory!.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HotelDbContext>();
            var first = await db.Set<Phong>().SingleAsync(p => p.MaPhong == roomA.Id);
            first.CleaningStartedAt = DateTimeOffset.UtcNow.AddMinutes(-61);
            await db.SaveChangesAsync();
        }
        roomsAfter = await reception.GetFromJsonAsync<RoomItem[]>("/api/rooms");
        Assert.Equal(roomA.Id, Assert.Single(roomsAfter!, r => r.CleaningOverdue).Id);
        foreach (var room in roomsAfter!)
        {
            Assert.NotNull(room.CleaningStartedAt);
            var endpoint = $"/api/rooms/{room.Id}/finish-cleaning";
            var token = new { startedAt = room.CleaningStartedAt };
            Assert.Equal(HttpStatusCode.Forbidden, (await PostJson(director, endpoint, token)).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await PostJson(reception, endpoint,
                new { startedAt = room.CleaningStartedAt.Value.AddDays(-1) })).StatusCode);
            (await PostJson(reception, endpoint, token)).EnsureSuccessStatusCode();
            Assert.Equal(HttpStatusCode.Conflict, (await PostJson(reception, endpoint, token)).StatusCode);
        }
        Assert.All((await reception.GetFromJsonAsync<RoomItem[]>("/api/rooms"))!,
            r => Assert.Equal("available", r.Now));

        // --- 4.7 Reprint after room price changes must preserve original locked figures ---
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HotelDbContext>();
            var typeA = await db.Set<LoaiPhong>().SingleAsync(t => t.MaLoaiPhong == 1);
            typeA.DonGia = 999000m;
            await db.SaveChangesAsync();
        }

        var reprinted = await reception.GetFromJsonAsync<InvoiceDetailDto>($"/api/invoices/{paidInvoice.Id}");
        Assert.NotNull(reprinted);
        Assert.Equal(672500m, reprinted!.Total);
        Assert.Equal(732500m, reprinted.RoomTotal);
        Assert.Equal(40000m, reprinted.ServiceTotal);

        // --- 4.8 BM7 history shows checkout date, status, invoice id, individual room total & combined invoice total ---
        var historyA = await reception.GetFromJsonAsync<PagedResult<StayHistoryItem>>("/api/guests/history?q=001000000001");
        Assert.NotNull(historyA);
        Assert.Single(historyA!.Items);
        Assert.Equal(paidInvoice.Id, historyA.Items[0].InvoiceId);
        Assert.Equal("Đã thanh toán", historyA.Items[0].InvoiceStatus);
        Assert.Equal(562500m, historyA.Items[0].RoomTotal);
        Assert.Equal(502500m, historyA.Items[0].StayTotal);
        Assert.Equal(112500m, paidInvoice.Lines.Single(l => l.RoomNumber == "101").SurchargeAmount);
        Assert.Equal(672500m, historyA.Items[0].InvoiceTotal);
        Assert.Equal(today, historyA.Items[0].CheckoutDate);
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

    private static async Task Login(HttpClient client, string username, string password)
    {
        (await PostJson(client, "/api/session", new { username, password })).EnsureSuccessStatusCode();
    }

    private static async Task LoginAndChangePassword(HttpClient client, string username, string current, string next)
    {
        await Login(client, username, current);
        (await PostJson(client, "/api/session/password", new { current, password = next })).EnsureSuccessStatusCode();
    }
}

