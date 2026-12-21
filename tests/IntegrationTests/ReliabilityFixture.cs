using System.Net.Http.Json;
using HotelManagementApp.BUS;
using HotelManagementApp.DAL;
using HotelManagementApp.DAL.Entities;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace IntegrationTests;

public sealed class SqlTheoryAttribute : TheoryAttribute
{
    public SqlTheoryAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("TEST_SQL_SERVER")))
            Skip = "Requires an isolated SQL Server test database.";
    }
}

// Serialize SQL fixtures, not requests inside a test. Each run owns one uniquely named database.
[CollectionDefinition("SQL", DisableParallelization = true)]
public sealed class SqlCollection;

public sealed class ReliabilityFixture : IAsyncLifetime
{
    private readonly string database = $"HotelReliability_{Guid.NewGuid():N}";
    private WebApplicationFactory<Program>? factory;
    public string Connection { get; private set; } = "";
    public HttpClient Admin { get; private set; } = null!;
    public HttpClient A { get; private set; } = null!;
    public HttpClient B { get; private set; } = null!;
    public HttpClient Anonymous { get; private set; } = null!;
    public string Password { get; } = Guid.NewGuid().ToString("N");
    public static string Key() => Guid.NewGuid().ToString("N")[..15];
    private static string GuestDocument() => "T1" + Key();
    public static DateOnly Today => RoomService.TodayVietnam();

    public HotelDbContext Context(params IInterceptor[] interceptors)
    {
        // Setup, inspection and fault injection never reuse live HTTP request connections.
        var connection = new SqlConnectionStringBuilder(Connection) { Pooling = false }.ConnectionString;
        return new(new DbContextOptionsBuilder<HotelDbContext>().UseSqlServer(connection)
            .AddInterceptors(interceptors).Options);
    }

    public async Task InitializeAsync()
    {
        var server = Environment.GetEnvironmentVariable("TEST_SQL_SERVER");
        if (string.IsNullOrWhiteSpace(server)) return;
        Connection = new SqlConnectionStringBuilder
        {
            DataSource = server, InitialCatalog = database, IntegratedSecurity = true,
            TrustServerCertificate = true, ConnectTimeout = 15
        }.ConnectionString;
        var initial = Guid.NewGuid().ToString("N");
        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Development");
            b.UseSetting("ConnectionStrings:DefaultConnection", Connection);
            b.UseSetting("Database:Initialize", "true");
            b.UseSetting("Bootstrap:Password", initial);
        });
        try
        {
            Anonymous = factory.CreateClient();
            Admin = await Activate("admin");
            A = await Activate("desk_a");
            B = await Activate("desk_b");
        }
        catch
        {
            await DisposeAsync();
            throw;
        }

        async Task<HttpClient> Activate(string username)
        {
            if (username != "admin")
                (await Admin.PostAsJsonAsync("/api/access/accounts", new NewAccount(username, username, null, initial, [3])))
                    .EnsureSuccessStatusCode();
            var client = factory.CreateClient();
            client.DefaultRequestHeaders.Add("X-Hotel-Request", "1");
            (await client.PostAsJsonAsync("/api/session", new { username, password = initial })).EnsureSuccessStatusCode();
            (await client.PostAsJsonAsync("/api/session/password", new { current = initial, password = Password })).EnsureSuccessStatusCode();
            (await client.PostAsJsonAsync("/api/session", new { username, password = Password })).EnsureSuccessStatusCode();
            return client;
        }
    }

    public async Task DisposeAsync()
    {
        if (factory is null) return;
        await factory.DisposeAsync();
        factory = null;
        DropOwnedDatabase(Connection, database);
    }

    internal static void DropOwnedDatabase(string connection, string name)
    {
        var builder = new SqlConnectionStringBuilder(connection);
        if (builder.InitialCatalog != name ||
            !System.Text.RegularExpressions.Regex.IsMatch(name, @"\AHotel(?:(?:Phase[345]Test|Reliability)_[a-f0-9]{32}|ManagementApp_E2E_[a-f0-9]{32}(?:_Demo)?)\z"))
            throw new InvalidOperationException("Unexpected test database.");
        using var pool = new SqlConnection(connection);
        SqlConnection.ClearPool(pool);
        builder.InitialCatalog = "master";
        builder.Pooling = false;
        using var server = new SqlConnection(builder.ConnectionString);
        server.Open();
        using var command = server.CreateCommand();
        command.CommandText = $"IF DB_ID(@name) IS NOT NULL BEGIN ALTER DATABASE [{name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{name}]; END";
        command.Parameters.AddWithValue("@name", name);
        command.ExecuteNonQuery();
    }

    public async Task<Phong> Room()
    {
        await using var db = Context();
        var room = new Phong { TenPhong = Key(), MaLoaiPhong = 1, TinhTrang = "Trống" };
        db.Add(room);
        await db.SaveChangesAsync();
        return room;
    }

    public static GuestInput Guest(string? document = null) => new("Khách thử", 1, document ?? GuestDocument(), "0900000000", "Hà Nội");
    public static ReservationInput Booking(int room, int start = 0, int end = 2) =>
        new(room, Today.AddDays(start), Today.AddDays(end), 1, 0, null, new("Khách thử", GuestDocument(), "0900000000"));
    public static StayInput Stay(int room, int? source = null) =>
        new(room, Today, Today.AddDays(2), source, [new("Khách thử", 1, GuestDocument(), "0900000000", "Huế")]);
    public static async Task<T> Post<T>(HttpClient client, string path, object input)
    {
        using var response = await client.PostAsJsonAsync("/api/" + path, input);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }
    public async Task<StayDto> Occupied() => await Post<StayDto>(A, "stays", Stay((await Room()).MaPhong));
    public async Task<ServiceDto> Service() => await Post<ServiceDto>(Admin, "services", new ServiceInput(Key(), "chai", 10000));
}
