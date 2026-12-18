using System.Net.Http.Json;
using HotelManagementApp.BUS;
using HotelManagementApp.DAL;
using HotelManagementApp.DAL.Entities;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace IntegrationTests;

[Collection("SQL")]
public sealed class DatabaseBootstrapTests : IDisposable
{
    private readonly string name = $"HotelManagementApp_E2E_{Guid.NewGuid():N}";
    private readonly string admin = Guid.NewGuid().ToString("N");
    private readonly string staff = Guid.NewGuid().ToString("N");
    private string Connection(string catalog) => new SqlConnectionStringBuilder
    {
        DataSource = Environment.GetEnvironmentVariable("TEST_SQL_SERVER"), InitialCatalog = catalog,
        IntegratedSecurity = true, TrustServerCertificate = true
    }.ConnectionString;

    private HotelDbContext Context(bool demo) => new(new DbContextOptionsBuilder<HotelDbContext>()
        .UseSqlServer(Connection(demo ? name + "_Demo" : name)).Options);

    private WebApplicationFactory<Program> Host(bool? seed, string? password = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("ConnectionStrings:DefaultConnection", Connection(name));
            b.UseSetting("Database:Initialize", "true");
            if (seed.HasValue) b.UseSetting("Database:SeedDemoData", seed.Value.ToString());
            b.UseSetting("Bootstrap:Password", admin);
            b.UseSetting("Bootstrap:DemoPassword", password ?? staff);
        });

    [SqlFact]
    public async Task DefaultIsEmptyAndSwitchingPreservesBothCatalogs()
    {
        await using var prod = Host(null);
        using var client = prod.CreateClient();
        Assert.Contains("\"mode\":\"production\"", await client.GetStringAsync("/api/health"));
        await using var db = Context(false);
        Assert.Equal("admin", (await db.Set<NguoiDung>().SingleAsync()).TenDangNhap);
        Assert.False(await db.Set<Phong>().AnyAsync());
        Assert.False(await db.Set<KhachHang>().AnyAsync());
        Assert.False(await db.Set<DichVu>().AnyAsync());
        Assert.False(await db.Set<BaoCaoDoanhThu>().AnyAsync());
        db.Add(new Phong { TenPhong = "P001", MaLoaiPhong = 1, TinhTrang = "Trống" });
        await db.SaveChangesAsync();

        await using var demo = Host(true);
        using var sample = demo.CreateClient();
        Assert.Contains("\"mode\":\"demo\"", await sample.GetStringAsync("/api/health"));
        await using var other = Context(true);
        Assert.Equal(50, await other.Set<Phong>().CountAsync());
        Assert.Equal(200, await other.Set<KhachHang>().CountAsync());
        Assert.Equal(10, await other.Set<DichVu>().CountAsync());
        Assert.Equal(100, await other.Set<PhieuDatPhong>().CountAsync());
        Assert.Equal(300, await other.Set<PhieuThue>().CountAsync());
        Assert.Equal(250, await other.Set<HoaDon>().CountAsync());
        var reports = await other.Set<BaoCaoDoanhThu>().ToListAsync();
        Assert.Equal(12, reports.Count);
        foreach (var r in reports)
        {
            var expected = await other.Set<HoaDon>()
                .Where(h => h.NgayThanhToan.Month == r.Thang && h.NgayThanhToan.Year == r.Nam)
                .SumAsync(h => h.TienPhong);
            Assert.True(expected > 0);
            Assert.Equal(expected, r.TongDoanhThu);
        }
        await using var restored = Host(false);
        using var again = restored.CreateClient();
        Assert.Equal("P001", (await db.Set<Phong>().AsNoTracking().SingleAsync()).TenPhong);
        Assert.Single(await db.Set<NguoiDung>().ToListAsync());
    }

    [SqlFact]
    public async Task LoginAndRestartKeepPasswordsAndEdits()
    {
        string hash;
        await using (var first = Host(true))
        {
            using var client = first.CreateClient();
            client.DefaultRequestHeaders.Add("X-Hotel-Request", "1");
            foreach (var (username, role) in new[] { ("director", 2), ("reception", 3) })
            {
                using var response = await client.PostAsJsonAsync("/api/session", new { username, password = staff });
                response.EnsureSuccessStatusCode();
                var result = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
                Assert.Equal(role, result.GetProperty("role").GetInt32());
                Assert.True(result.GetProperty("mustChange").GetBoolean());
            }
            using var change = await client.PostAsJsonAsync("/api/session/password",
                new { current = staff, password = Guid.NewGuid().ToString("N") });
            change.EnsureSuccessStatusCode();
            await using var db = Context(true);
            hash = (await db.Set<NguoiDung>().SingleAsync(u => u.TenDangNhap == "reception")).MatKhau;
            var room = await db.Set<Phong>().SingleAsync(p => p.TenPhong == "101");
            room.TenPhong = "MANUAL";
            await db.SaveChangesAsync();
        }
        await using var restart = Host(true, "");
        using var reloaded = restart.CreateClient();
        await using var after = Context(true);
        var user = await after.Set<NguoiDung>().SingleAsync(u => u.TenDangNhap == "reception");
        Assert.False(user.YeuCauDoiMatKhau);
        Assert.Equal(hash, user.MatKhau);
        Assert.True(await after.Set<Phong>().AnyAsync(p => p.TenPhong == "MANUAL"));
        Assert.Equal(50, await after.Set<Phong>().CountAsync());
        Assert.Equal(3, await after.Set<NguoiDung>().CountAsync());
        Assert.Equal(12, await after.Set<BaoCaoDoanhThu>().CountAsync());
        Assert.Equal(1, await after.Set<NhatKy>().CountAsync(x => x.ThaoTac == "Khởi tạo demo Docker"));
    }

    [SqlFact]
    public async Task RollbackWhenBootstrapFailsAndRetryOnSameDatabase()
    {
        await using var db = Context(true);
        var access = new AccessService(new AccessStore(db));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            DatabaseBootstrap.Initialize(db, access, true, admin, admin));
        await Assert.ThrowsAsync<AccessError>(() =>
            DatabaseBootstrap.Initialize(db, access, true, admin, "short"));
        await using var retry = Context(true);
        Assert.False(await retry.Set<NguoiDung>().AnyAsync());
        Assert.False(await retry.Set<NhatKy>().AnyAsync());
        await DatabaseBootstrap.Initialize(retry, new AccessService(new AccessStore(retry)), true, admin, staff);
        Assert.Equal(250, await retry.Set<HoaDon>().CountAsync());
    }

    [SqlFact]
    public async Task RejectsPreExistingDataAndWrongDatabase()
    {
        await using var db = Context(true);
        var access = new AccessService(new AccessStore(db));
        await db.Database.MigrateAsync();
        db.Add(new Phong { TenPhong = "KEEP", MaLoaiPhong = 1, TinhTrang = "Trống" });
        await db.SaveChangesAsync();
        var error = await Assert.ThrowsAsync<SqlException>(() =>
            DatabaseBootstrap.Initialize(db, access, true, admin, staff));
        Assert.Equal(51001, error.Number);
        Assert.False(await db.Set<NguoiDung>().AnyAsync());
        Assert.Equal("KEEP", (await db.Set<Phong>().SingleAsync()).TenPhong);
        await using var prod = Context(false);
        await Assert.ThrowsAsync<InvalidOperationException>(() => DatabaseBootstrap.Initialize(
            prod, new AccessService(new AccessStore(prod)), true, admin, staff));
    }

    public void Dispose()
    {
        foreach (var catalog in new[] { name, name + "_Demo" })
            ReliabilityFixture.DropOwnedDatabase(Connection(catalog), catalog);
    }
}
