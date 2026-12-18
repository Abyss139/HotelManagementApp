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

public sealed class Phase5SqlTests : IAsyncLifetime
{
    private const string AdminPassword = "AdminPassword!2026";
    private const string StaffPassword = "StaffPassword!2026";
    private string? _connectionString;
    private string? _dbName;
    private WebApplicationFactory<Program>? _factory;

    public async Task InitializeAsync()
    {
        var server = Environment.GetEnvironmentVariable("TEST_SQL_SERVER") ?? @"localhost\MSSQLSERVER1";
        _dbName = $"HotelPhase5Test_{Guid.NewGuid():N}";
        var candidate = $"Server={server};Database={_dbName};Trusted_Connection=True;TrustServerCertificate=True";

        try
        {
            await using var master = new SqlConnection($"Server={server};Database=master;Trusted_Connection=True;TrustServerCertificate=True;Connect Timeout=3");
            await master.OpenAsync();
        }
        catch
        {
            try
            {
                server = "localhost";
                candidate = $"Server={server};Database={_dbName};Trusted_Connection=True;TrustServerCertificate=True";
                await using var master = new SqlConnection($"Server={server};Database=master;Trusted_Connection=True;TrustServerCertificate=True;Connect Timeout=3");
                await master.OpenAsync();
            }
            catch
            {
                _dbName = null;
                return;
            }
        }

        _connectionString = candidate;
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
            var builder = new SqlConnectionStringBuilder(_connectionString) { InitialCatalog = "master" };
            await using var conn = new SqlConnection(builder.ConnectionString);
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = $"IF DB_ID(N'{_dbName}') IS NOT NULL BEGIN ALTER DATABASE [{_dbName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{_dbName}]; END";
            await cmd.ExecuteNonQueryAsync();
        }
    }

    [Fact]
    public async Task Phase5RulesAndMonthlyRevenueReportOnSqlServer()
    {
        if (_factory is null) return;

        using var director = CreateClient();
        await Login(director, "director", StaffPassword + "1");
        using var reception = CreateClient();
        await Login(reception, "reception", StaffPassword + "1");

        // --- 5.4 Permission checks ---
        Assert.Equal(HttpStatusCode.Forbidden, (await reception.GetAsync("/api/rules")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await PutJson(reception, "/api/rules/max-guests", new MaxGuestsInput(4))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await PostJson(director, "/api/revenue-reports", new RevenueReportInput(12, 2026))).StatusCode);

        // Setup rooms 101 (A) & 102 (B) and service
        var rooms = (await (await PostJson(director, "/api/rooms/batch", new[]
        {
            new RoomBatchItem("101", 1, null),
            new RoomBatchItem("102", 2, null)
        })).Content.ReadFromJsonAsync<RoomItem[]>())!;
        var roomA = rooms.Single(r => r.Number == "101");
        var roomB = rooms.Single(r => r.Number == "102");
        var water = (await (await PostJson(director, "/api/services", new ServiceInput("Nước suối", "Chai", 20000)))
            .Content.ReadFromJsonAsync<ServiceDto>())!;

        var today = RoomService.TodayVietnam();
        var tomorrow = today.AddDays(1);

        // --- 5.1 Schedule future price change for Type A (180,000 effective tomorrow) ---
        var schedResp = await PutJson(director, "/api/rules/room-types/1",
            new RoomTypeInput("A", 150000m, "Đang áp dụng", 180000m, tomorrow));
        schedResp.EnsureSuccessStatusCode();

        // Today's room query shows 150k, tomorrow's room query shows 180k
        var todayRooms = await reception.GetFromJsonAsync<RoomItem[]>("/api/rooms?type=A");
        Assert.Equal(150000m, todayRooms![0].Price);
        var tomorrowRooms = await reception.GetFromJsonAsync<RoomItem[]>(
            $"/api/rooms?type=A&start={tomorrow:yyyy-MM-dd}&end={tomorrow.AddDays(1):yyyy-MM-dd}");
        Assert.Equal(180000m, tomorrowRooms![0].Price);

        // Check in Room A today (3 guests incl. 1 foreign, 2 days ago, deposit 100k, service 40k) + Room B today (2 domestic)
        var resA = (await (await PostJson(reception, "/api/reservations", new ReservationInput(
            roomA.Id, today, today.AddDays(2), 3, 100000m, null,
            new("Khách A1", "001000000011", "0901000011")))).Content.ReadFromJsonAsync<ReservationDto>())!;
        var stayA = (await (await PostJson(reception, "/api/stays", new StayInput(
            roomA.Id, today.AddDays(-2), today.AddDays(2), resA.Id,
            [
                new("Khách A1", 1, "001000000011", "0901000011", "HCM"),
                new("Khách A2", 1, "001000000012", "0901000012", "HCM"),
                new("Foreign A3", 2, "P11223344", "0901000013", "Tokyo")
            ]))).Content.ReadFromJsonAsync<StayDto>())!;
        Assert.Equal(150000m, stayA.Price); // Locked at check-in price

        // Deactivating Type A while Room 101 has an active stay must be blocked
        var stopTypeA = await PutJson(director, "/api/rules/room-types/1",
            new RoomTypeInput("A", 150000m, "Ngừng áp dụng", 180000m, tomorrow));
        Assert.Equal(HttpStatusCode.BadRequest, stopTypeA.StatusCode);

        var stayB = (await (await PostJson(reception, "/api/stays", new StayInput(
            roomB.Id, today, today.AddDays(1), null,
            [
                new("Khách B1", 1, "002000000011", "0902000011", "Hà Nội"),
                new("Khách B2", 1, "002000000012", "0902000012", "Hà Nội")
            ]))).Content.ReadFromJsonAsync<StayDto>())!;

        (await PostJson(reception, $"/api/stays/{stayA.Id}/services", new ServiceUsageInput(water.Id, 2))).EnsureSuccessStatusCode();
        (await PostJson(reception, "/api/invoices",
            new InvoiceCreateInput([stayA.Id, stayB.Id], "Công ty Nghiệm Thu", "HCM", today, 672500m))).EnsureSuccessStatusCode();

        // --- 5.2 Guest types & max guests; edit guest with stopped guest type ---
        var vipType = (await (await PostJson(director, "/api/rules/guest-types", new GuestTypeInput("VIP", 1.2m)))
            .Content.ReadFromJsonAsync<GuestTypeDto>())!;
        var vipGuest = (await (await PostJson(reception, "/api/guests",
            new GuestInput("Khách VIP", vipType.Id, "079099999999", "0909999999", "HCM")))
            .Content.ReadFromJsonAsync<GuestDto>())!;
        (await PutJson(director, $"/api/rules/guest-types/{vipType.Id}",
            new GuestTypeInput("VIP", 1.2m, "Ngừng nhận"))).EnsureSuccessStatusCode();

        // Updating existing guest keeping stopped type succeeds
        (await PutJson(reception, $"/api/guests/{vipGuest.Id}",
            new GuestInput("Khách VIP Updated", vipType.Id, "079099999999", "0909999999", "Đà Nẵng"))).EnsureSuccessStatusCode();

        // Update max guests to 4
        (await PutJson(director, "/api/rules/max-guests", new MaxGuestsInput(4))).EnsureSuccessStatusCode();

        // --- 5.3 Surcharge batch: block modifying already-effective rule, accept valid future rule ---
        var badSurcharge = await PostJson(director, "/api/rules/surcharges/batch", new[]
        {
            new SurchargeBatchItem(4, 30m, tomorrow),
            new SurchargeBatchItem(3, 50m, new DateOnly(2000, 1, 1)) // already effective!
        });
        Assert.Equal(HttpStatusCode.BadRequest, badSurcharge.StatusCode);

        var goodSurcharge = await PostJson(director, "/api/rules/surcharges/batch", new[]
        {
            new SurchargeBatchItem(4, 30m, tomorrow)
        });
        goodSurcharge.EnsureSuccessStatusCode();

        // --- 5.5 & 5.6 BM5 monthly revenue report: 732,500 đ, idempotent upsert, zero-revenue month ---
        var rep1Resp = await PostJson(reception, "/api/revenue-reports", new RevenueReportInput(today.Month, today.Year));
        rep1Resp.EnsureSuccessStatusCode();
        var rep1 = (await rep1Resp.Content.ReadFromJsonAsync<RevenueReportDto>())!;
        Assert.Equal(732500m, rep1.TotalRevenue);
        Assert.Equal(562500m, rep1.Lines.Single(l => l.RoomTypeName == "A").Revenue);
        Assert.Equal(170000m, rep1.Lines.Single(l => l.RoomTypeName == "B").Revenue);

        // Regenerate same period -> still exactly 1 report in DB
        var rep2Resp = await PostJson(reception, "/api/revenue-reports", new RevenueReportInput(today.Month, today.Year));
        rep2Resp.EnsureSuccessStatusCode();
        var rep2 = (await rep2Resp.Content.ReadFromJsonAsync<RevenueReportDto>())!;
        Assert.Equal(rep1.Id, rep2.Id);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HotelDbContext>();
            var count = await db.Set<BaoCaoDoanhThu>().CountAsync(r => r.Thang == today.Month && r.Nam == today.Year);
            Assert.Equal(1, count);
        }

        // Zero-revenue month
        var zeroRep = (await (await PostJson(reception, "/api/revenue-reports", new RevenueReportInput(1, 2020)))
            .Content.ReadFromJsonAsync<RevenueReportDto>())!;
        Assert.Equal(0m, zeroRep.TotalRevenue);
        Assert.All(zeroRep.Lines, l => Assert.Equal(0m, l.Percentage));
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

