using HotelManagementApp.BUS;
using HotelManagementApp.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementApp.DAL;

public static class DatabaseBootstrap
{
    public static string DemoCatalog(string catalog)
    {
        if (catalog is not ("HotelManagementApp" or "HotelManagementApp_Dev") &&
            !(catalog.StartsWith("HotelManagementApp_E2E_", StringComparison.Ordinal) &&
              Guid.TryParseExact(catalog["HotelManagementApp_E2E_".Length..], "N", out _)))
            throw new InvalidOperationException("Chỉ tạo demo từ cấu hình HotelManagementApp hoặc HotelManagementApp_Dev.");
        return catalog + "_Demo";
    }

    public static async Task Initialize(HotelDbContext db, AccessService access, bool seedDemo,
        string? adminPassword, string? demoPassword)
    {
        var catalog = db.Database.GetDbConnection().Database;
        if (seedDemo && !catalog.EndsWith("_Demo", StringComparison.Ordinal))
            throw new InvalidOperationException("Không được nạp dữ liệu mẫu vào CSDL vận hành.");

        await db.Database.MigrateAsync();
        await using var tx = await db.Database.BeginTransactionAsync();
        // Two API replicas may finish migration together. Only one may bootstrap the catalog.
        await db.Database.ExecuteSqlRawAsync("""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = 'HotelBootstrap', @LockMode = 'Exclusive',
                @LockOwner = 'Transaction', @LockTimeout = 20000;
            IF @result < 0 THROW 51003, 'Cannot lock hotel bootstrap.', 1;
            """);

        if (await db.Set<NguoiDung>().AnyAsync())
        {
            if (seedDemo && !await db.Set<NhatKy>().AnyAsync(x => x.ThaoTac == "Khởi tạo demo Docker"))
                throw new InvalidOperationException("CSDL demo đã có người dùng từ nguồn khác. Không nạp thêm dữ liệu.");
            await tx.CommitAsync();
            return;
        }

        if (string.IsNullOrWhiteSpace(adminPassword))
            throw new InvalidOperationException("Lần đầu chạy, dùng scripts/Start-HotelSql.ps1 -FirstRun hoặc cấu hình Bootstrap__Password.");
        if (seedDemo && (string.IsNullOrWhiteSpace(demoPassword) || demoPassword == adminPassword))
            throw new InvalidOperationException("Đặt HOTEL_DEMO_PASSWORD riêng với HOTEL_ADMIN_PASSWORD khi tạo demo.");

        await access.Create("admin", new("admin", "Quản trị hệ thống", null, adminPassword, [1]));
        if (seedDemo)
        {
            await access.Create("admin", new("director", "Giám đốc mẫu", null, demoPassword!, [2]));
            await access.Create("admin", new("reception", "Lễ tân mẫu", null, demoPassword!, [3]));
            await using var stream = typeof(DatabaseBootstrap).Assembly.GetManifestResourceStream("Seed-Demo.sql")
                ?? throw new InvalidOperationException("Thiếu tài nguyên Seed-Demo.sql.");
            using var reader = new StreamReader(stream);
            var seedSql = await reader.ReadToEndAsync();
            await db.Database.ExecuteSqlRawAsync("""
                IF OBJECT_ID(N'dbo.TR_HoaDon_Immutable', N'TR') IS NOT NULL
                    DISABLE TRIGGER [dbo].[TR_HoaDon_Immutable] ON [dbo].[HOADON];
                IF OBJECT_ID(N'dbo.TR_ChiTietHoaDon_Immutable', N'TR') IS NOT NULL
                    DISABLE TRIGGER [dbo].[TR_ChiTietHoaDon_Immutable] ON [dbo].[CT_HOADON];
                """);
            await db.Database.ExecuteSqlRawAsync(seedSql);
            // Triggers stay scoped to the bootstrap transaction; rollback automatically restores them.
            await db.Database.ExecuteSqlRawAsync("""
                IF OBJECT_ID(N'dbo.TR_HoaDon_Immutable', N'TR') IS NOT NULL
                    ENABLE TRIGGER [dbo].[TR_HoaDon_Immutable] ON [dbo].[HOADON];
                IF OBJECT_ID(N'dbo.TR_ChiTietHoaDon_Immutable', N'TR') IS NOT NULL
                    ENABLE TRIGGER [dbo].[TR_ChiTietHoaDon_Immutable] ON [dbo].[CT_HOADON];
                """);

            var periods = await db.Set<HoaDon>()
                .Select(x => new { x.NgayThanhToan.Year, x.NgayThanhToan.Month })
                .Distinct().OrderBy(x => x.Year).ThenBy(x => x.Month).ToListAsync();
            var reports = new ReportStore(db);
            foreach (var period in periods)
                await reports.GenerateInTransaction("reception", period.Month, period.Year);

            db.Add(new NhatKy
            {
                TenDangNhap = "admin", ThaoTac = "Khởi tạo demo Docker",
                DoiTuong = catalog, ThoiGian = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }
        await tx.CommitAsync();
    }
}
