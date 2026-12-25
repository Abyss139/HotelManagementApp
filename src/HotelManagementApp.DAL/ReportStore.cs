using HotelManagementApp.BUS;
using HotelManagementApp.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementApp.DAL;

public sealed class ReportStore(HotelDbContext db) : IReportStore
{
    public async Task<RevenueReportDto> Generate(string actor, int month, int year)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var report = await GenerateInTransaction(actor, month, year);
        await tx.CommitAsync();
        return report;
    }

    internal async Task<RevenueReportDto> GenerateInTransaction(string actor, int month, int year)
    {
        var periodStart = new DateTime(year, month, 1);
        var periodEnd = periodStart.AddMonths(1);

        var roomTypes = await db.Set<LoaiPhong>().AsNoTracking()
            .OrderBy(t => t.MaLoaiPhong)
            .Select(t => new { t.MaLoaiPhong, t.TenLoaiPhong })
            .ToArrayAsync();

        var revenueRows = await (
            from hd in db.Set<HoaDon>().AsNoTracking()
            join cthd in db.Set<ChiTietHoaDon>().AsNoTracking() on hd.MaHoaDon equals cthd.MaHoaDon
            join pt in db.Set<PhieuThue>().AsNoTracking() on cthd.MaPhieuThue equals pt.MaPhieuThue
            where hd.NgayThanhToan >= periodStart && hd.NgayThanhToan < periodEnd
            group cthd.ThanhTien by pt.MaLoaiPhong into g
            select new { RoomTypeId = g.Key, Total = g.Sum() }
        ).ToDictionaryAsync(x => x.RoomTypeId, x => x.Total);

        var (total, lines) = RevenueCalculator.Compute(
            roomTypes.Select(t => (t.MaLoaiPhong, t.TenLoaiPhong)).ToArray(),
            revenueRows);

        var report = await db.Set<BaoCaoDoanhThu>()
            .SingleOrDefaultAsync(r => r.Thang == month && r.Nam == year);

        if (report is null)
        {
            report = new BaoCaoDoanhThu
            {
                Thang = month,
                Nam = year,
                TongDoanhThu = total
            };
            db.Set<BaoCaoDoanhThu>().Add(report);
            await db.SaveChangesAsync();
        }
        else
        {
            report.TongDoanhThu = total;
            var oldLines = await db.Set<ChiTietBaoCaoDoanhThu>()
                .Where(c => c.MaBaoCao == report.MaBaoCao)
                .ToListAsync();
            db.Set<ChiTietBaoCaoDoanhThu>().RemoveRange(oldLines);
            await db.SaveChangesAsync();
        }

        foreach (var line in lines)
        {
            db.Set<ChiTietBaoCaoDoanhThu>().Add(new ChiTietBaoCaoDoanhThu
            {
                MaBaoCao = report.MaBaoCao,
                MaLoaiPhong = line.RoomTypeId,
                DoanhThu = line.Revenue,
                TiLe = line.Percentage
            });
        }

        db.Set<NhatKy>().Add(new NhatKy
        {
            TenDangNhap = actor,
            ThaoTac = "Lập báo cáo doanh thu tháng",
            DoiTuong = $"Doanh thu tháng {month:D2}/{year} ({total:N0} đ)",
            ThoiGian = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        return new RevenueReportDto(report.MaBaoCao, report.Thang, report.Nam, report.TongDoanhThu, lines);
    }

    public Task<ServiceRevenue[]> ServiceTotals(int month, int year)
    {
        var start = new DateTime(year, month, 1);
        var end = start.AddMonths(1);
        return (from hd in db.Set<HoaDon>().AsNoTracking()
                join line in db.Set<ChiTietHoaDon>() on hd.MaHoaDon equals line.MaHoaDon
                join usage in db.Set<SuDungDichVu>() on line.MaPhieuThue equals usage.MaPhieuThue
                join svc in db.Set<DichVu>() on usage.MaDichVu equals svc.MaDichVu
                where hd.NgayThanhToan >= start && hd.NgayThanhToan < end
                group usage by new { svc.MaDichVu, svc.TenDichVu, svc.DonViTinh } into g
                orderby g.Key.MaDichVu
                select new ServiceRevenue(g.Key.MaDichVu, g.Key.TenDichVu, g.Key.DonViTinh,
                    g.Sum(x => (long)x.SoLuong), g.Sum(x => x.ThanhTien))).ToArrayAsync();
    }

    public Task<RevenueReportSummaryDto[]> List() =>
        db.Set<BaoCaoDoanhThu>().AsNoTracking()
            .OrderByDescending(r => r.Nam)
            .ThenByDescending(r => r.Thang)
            .Select(r => new RevenueReportSummaryDto(r.MaBaoCao, r.Thang, r.Nam, r.TongDoanhThu))
            .ToArrayAsync();

    public async Task<RevenueReportDto?> Get(int id)
    {
        var report = await db.Set<BaoCaoDoanhThu>().AsNoTracking()
            .SingleOrDefaultAsync(r => r.MaBaoCao == id);
        if (report is null) return null;

        var lines = await (
            from c in db.Set<ChiTietBaoCaoDoanhThu>().AsNoTracking()
            join t in db.Set<LoaiPhong>().AsNoTracking() on c.MaLoaiPhong equals t.MaLoaiPhong
            where c.MaBaoCao == id
            orderby t.MaLoaiPhong
            select new RevenueReportLineDto(c.MaLoaiPhong, t.TenLoaiPhong, c.DoanhThu, c.TiLe)
        ).ToArrayAsync();

        return new RevenueReportDto(report.MaBaoCao, report.Thang, report.Nam, report.TongDoanhThu, lines);
    }
}

