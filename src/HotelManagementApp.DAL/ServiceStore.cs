using HotelManagementApp.BUS;
using HotelManagementApp.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementApp.DAL;

public sealed class ServiceStore(HotelDbContext db) : IServiceStore
{
    private const string ActiveService = "Đang cung cấp";
    private const string ActiveStay = "Đang thuê";

    public Task<ServiceDto[]> ListServices(bool activeOnly)
    {
        var query = db.Set<DichVu>().AsNoTracking();
        if (activeOnly)
            query = query.Where(s => s.TrangThai == ActiveService);

        return query
            .OrderBy(s => s.MaDichVu)
            .Select(s => new ServiceDto(s.MaDichVu, $"DV{s.MaDichVu}", s.TenDichVu, s.DonViTinh, s.DonGia, s.TrangThai))
            .ToArrayAsync();
    }

    public async Task<ServiceDto> CreateService(string actor, ServiceInput input)
    {
        var existingNames = await db.Set<DichVu>().AsNoTracking().Select(s => s.TenDichVu).ToListAsync();
        if (existingNames.Any(n => string.Equals(n, input.Name, StringComparison.OrdinalIgnoreCase)))
            throw new ValidationError($"Dịch vụ '{input.Name}' đã tồn tại.");

        var entity = new DichVu
        {
            TenDichVu = input.Name,
            DonViTinh = input.Unit,
            DonGia = input.Price,
            TrangThai = ActiveService
        };
        await using var tx = await db.Database.BeginTransactionAsync();
        db.Set<DichVu>().Add(entity);
        await db.SaveChangesAsync();

        db.Set<NhatKy>().Add(new NhatKy
        {
            TenDangNhap = actor,
            ThaoTac = "Thêm dịch vụ",
            DoiTuong = NhatKy.Summary($"DV{entity.MaDichVu} ({entity.TenDichVu})"),
            ThoiGian = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        await tx.CommitAsync();
        return new ServiceDto(entity.MaDichVu, $"DV{entity.MaDichVu}", entity.TenDichVu, entity.DonViTinh, entity.DonGia, entity.TrangThai);
    }

    public async Task<ServiceDto> UpdateService(string actor, int id, ServiceInput input)
    {
        var entity = await db.Set<DichVu>().FindAsync(id)
            ?? throw new ValidationError("Không tìm thấy dịch vụ.");

        var otherNames = await db.Set<DichVu>().AsNoTracking()
            .Where(s => s.MaDichVu != id)
            .Select(s => s.TenDichVu)
            .ToListAsync();
        if (otherNames.Any(n => string.Equals(n, input.Name, StringComparison.OrdinalIgnoreCase)))
            throw new ValidationError($"Dịch vụ '{input.Name}' đã tồn tại.");

        if (entity.TenDichVu == input.Name && entity.DonViTinh == input.Unit &&
            entity.DonGia == input.Price && entity.TrangThai == input.Status)
            throw new NoChanges();
        entity.TenDichVu = input.Name;
        entity.DonViTinh = input.Unit;
        entity.DonGia = input.Price;
        entity.TrangThai = input.Status ?? entity.TrangThai;

        db.Set<NhatKy>().Add(new NhatKy
        {
            TenDangNhap = actor,
            ThaoTac = entity.TrangThai == ActiveService ? "Cập nhật dịch vụ" : "Ngừng cung cấp dịch vụ",
            DoiTuong = NhatKy.Summary($"DV{entity.MaDichVu} ({entity.TenDichVu})"),
            ThoiGian = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        return new ServiceDto(entity.MaDichVu, $"DV{entity.MaDichVu}", entity.TenDichVu, entity.DonViTinh, entity.DonGia, entity.TrangThai);
    }

    public Task<ServiceUsageDto[]> ListStayServices(int stayId) =>
        (from u in db.Set<SuDungDichVu>().AsNoTracking()
         join s in db.Set<DichVu>().AsNoTracking() on u.MaDichVu equals s.MaDichVu
         where u.MaPhieuThue == stayId
         orderby u.NgaySuDung descending, u.MaSuDung descending
         select new ServiceUsageDto(
             u.MaSuDung,
             u.MaPhieuThue,
             u.MaDichVu,
             s.TenDichVu,
             s.DonViTinh,
             u.NgaySuDung,
             u.SoLuong,
             u.DonGiaSuDung,
             u.ThanhTien))
        .ToArrayAsync();

    public async Task<ServiceUsageDto> RecordUsage(string actor, int stayId, ServiceUsageInput input)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var stay = await db.Set<PhieuThue>()
            .FromSqlInterpolated($"SELECT * FROM PHIEUTHUE WITH (UPDLOCK, HOLDLOCK) WHERE MaPhieuThue = {stayId}")
            .SingleOrDefaultAsync()
            ?? throw new ValidationError("Không tìm thấy phiếu thuê.");

        if (stay.TinhTrang != ActiveStay)
            throw new ConflictError("Phiếu thuê đã thanh toán, không thể ghi nhận thêm dịch vụ.");

        var service = await db.Set<DichVu>().AsNoTracking()
            .SingleOrDefaultAsync(s => s.MaDichVu == input.ServiceId)
            ?? throw new ValidationError("Không tìm thấy dịch vụ.");

        if (service.TrangThai != ActiveService)
            throw new ValidationError($"Dịch vụ '{service.TenDichVu}' đã ngừng cung cấp.");

        var amount = input.Quantity * service.DonGia;
        var usage = new SuDungDichVu
        {
            MaPhieuThue = stay.MaPhieuThue,
            MaDichVu = service.MaDichVu,
            NgaySuDung = DateTime.UtcNow,
            SoLuong = input.Quantity,
            DonGiaSuDung = service.DonGia,
            ThanhTien = amount
        };
        db.Set<SuDungDichVu>().Add(usage);
        await db.SaveChangesAsync();

        db.Set<NhatKy>().Add(new NhatKy
        {
            TenDangNhap = actor,
            ThaoTac = "Ghi nhận sử dụng dịch vụ",
            DoiTuong = NhatKy.Summary($"PT{stay.MaPhieuThue} · {service.TenDichVu} x{input.Quantity}"),
            ThoiGian = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        return new ServiceUsageDto(
            usage.MaSuDung,
            usage.MaPhieuThue,
            usage.MaDichVu,
            service.TenDichVu,
            service.DonViTinh,
            usage.NgaySuDung,
            usage.SoLuong,
            usage.DonGiaSuDung,
            usage.ThanhTien);
    }
}

