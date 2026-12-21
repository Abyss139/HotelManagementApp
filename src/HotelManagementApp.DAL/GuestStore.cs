using HotelManagementApp.BUS;
using HotelManagementApp.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementApp.DAL;

public sealed class GuestStore(HotelDbContext db) : IGuestStore
{
    private const string ActiveGuestType = "Đang nhận";
    private const string ActiveStay = "Đang thuê";

    public Task<GuestTypeDto[]> GuestTypes() =>
        db.Set<LoaiKhach>()
            .AsNoTracking()
            .OrderBy(t => t.MaLoaiKhach)
            .Select(t => new GuestTypeDto(t.MaLoaiKhach, t.TenLoaiKhach, t.HeSo, t.TrangThai))
            .ToArrayAsync();

    public async Task<PagedResult<GuestDto>> SearchGuests(string? q, int page, int pageSize)
    {
        var query = from k in db.Set<KhachHang>().AsNoTracking()
                    join t in db.Set<LoaiKhach>().AsNoTracking() on k.MaLoaiKhach equals t.MaLoaiKhach
                    select new { k, t };

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            int? idMatch = null;
            if (int.TryParse(term, out var num))
                idMatch = num;
            else if (term.StartsWith("KH", StringComparison.OrdinalIgnoreCase) && int.TryParse(term[2..], out var khNum))
                idMatch = khNum;

            query = query.Where(x =>
                (idMatch.HasValue && x.k.MaKhachHang == idMatch.Value) ||
                x.k.HoTen.Contains(term) ||
                x.k.CCCD.Contains(term) ||
                x.k.SoDienThoai.Contains(term));
        }

        var total = await query.CountAsync();

        var projected = query.Select(x => new
        {
            x.k.MaKhachHang,
            x.k.HoTen,
            x.k.MaLoaiKhach,
            x.t.TenLoaiKhach,
            x.k.CCCD,
            x.k.SoDienThoai,
            x.k.DiaChi,
            CurrentRoom = (
                from ct in db.Set<ChiTietPhieuThue>()
                join pt in db.Set<PhieuThue>() on ct.MaPhieuThue equals pt.MaPhieuThue
                join p in db.Set<Phong>() on pt.MaPhong equals p.MaPhong
                where ct.MaKhachHang == x.k.MaKhachHang && pt.TinhTrang == ActiveStay
                orderby pt.MaPhieuThue descending
                select p.TenPhong
            ).FirstOrDefault(),
            LastStayDate = (
                from ct in db.Set<ChiTietPhieuThue>()
                join pt in db.Set<PhieuThue>() on ct.MaPhieuThue equals pt.MaPhieuThue
                where ct.MaKhachHang == x.k.MaKhachHang
                select (DateOnly?)pt.NgayBatDauThue
            ).Max()
        });

        var rows = await projected
            .OrderByDescending(x => x.LastStayDate.HasValue)
            .ThenByDescending(x => x.LastStayDate)
            .ThenByDescending(x => x.MaKhachHang)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToArrayAsync();

        var items = rows.Select(x => new GuestDto(
            x.MaKhachHang,
            $"KH{x.MaKhachHang}",
            x.HoTen,
            x.MaLoaiKhach,
            x.TenLoaiKhach,
            x.CCCD,
            x.SoDienThoai,
            x.DiaChi,
            x.CurrentRoom,
            x.LastStayDate)).ToArray();

        return new(items, total, page, pageSize);
    }

    public async Task<GuestDto> CreateGuest(string actor, GuestInput input)
    {
        var guestType = await db.Set<LoaiKhach>().AsNoTracking()
            .SingleOrDefaultAsync(t => t.MaLoaiKhach == input.GuestTypeId);
        if (guestType is null || guestType.TrangThai != ActiveGuestType)
            throw new ValidationError("Loại khách không tồn tại hoặc đã ngừng nhận.", [new(1, "guestTypeId", "Loại khách không hợp lệ.")]);

        if (await db.Set<KhachHang>().AnyAsync(k => k.CCCD == input.Document))
            throw new ValidationError("Số CCCD / Hộ chiếu đã tồn tại trong hệ thống.", [new(1, "document", "Giấy tờ đã thuộc về khách hàng khác.")]);

        var entity = new KhachHang
        {
            HoTen = input.Name,
            MaLoaiKhach = input.GuestTypeId,
            CCCD = input.Document,
            SoDienThoai = input.Phone,
            DiaChi = input.Address
        };
        await using var tx = await db.Database.BeginTransactionAsync();
        db.Set<KhachHang>().Add(entity);
        await db.SaveChangesAsync();

        db.Set<NhatKy>().Add(new NhatKy
        {
            TenDangNhap = actor,
            ThaoTac = "Thêm hồ sơ khách hàng",
            DoiTuong = $"KH{entity.MaKhachHang}",
            ThoiGian = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        await tx.CommitAsync();
        return new GuestDto(
            entity.MaKhachHang, $"KH{entity.MaKhachHang}", entity.HoTen,
            entity.MaLoaiKhach, guestType.TenLoaiKhach, entity.CCCD,
            entity.SoDienThoai, entity.DiaChi, null, null);
    }

    public async Task<GuestDto> UpdateGuest(string actor, int id, GuestInput input)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var entity = await db.Set<KhachHang>()
            .FromSqlInterpolated($"SELECT * FROM CT_KHACHHANG WITH (UPDLOCK, HOLDLOCK) WHERE MaKhachHang = {id}")
            .SingleOrDefaultAsync()
            ?? throw new ValidationError("Không tìm thấy hồ sơ khách hàng.");
        if (input.Version != GuestDto.Fingerprint(entity.HoTen, entity.MaLoaiKhach, entity.CCCD,
                entity.SoDienThoai, entity.DiaChi))
            throw new ConflictError("Hồ sơ khách đã thay đổi. Hãy tải lại danh sách trước khi sửa.");

        var guestType = await db.Set<LoaiKhach>().AsNoTracking()
            .SingleOrDefaultAsync(t => t.MaLoaiKhach == input.GuestTypeId)
            ?? throw new ValidationError("Loại khách không tồn tại.", [new(1, "guestTypeId", "Loại khách không hợp lệ.")]);

        // Khi sửa hồ sơ được giữ loại cũ đã ngừng, khi đổi phải chọn loại đang nhận
        if (input.GuestTypeId != entity.MaLoaiKhach && guestType.TrangThai != ActiveGuestType)
            throw new ValidationError("Loại khách mới đã ngừng nhận.", [new(1, "guestTypeId", "Hãy chọn loại khách đang nhận.")]);

        if (await db.Set<KhachHang>().AnyAsync(k => k.CCCD == input.Document && k.MaKhachHang != id))
            throw new ValidationError("Số CCCD / Hộ chiếu đã thuộc về khách hàng khác.", [new(1, "document", "Giấy tờ bị trùng.")]);

        if (entity.HoTen == input.Name && entity.MaLoaiKhach == input.GuestTypeId &&
            entity.CCCD == input.Document && entity.SoDienThoai == input.Phone && entity.DiaChi == input.Address)
            throw new NoChanges();
        entity.HoTen = input.Name;
        entity.MaLoaiKhach = input.GuestTypeId;
        entity.CCCD = input.Document;
        entity.SoDienThoai = input.Phone;
        entity.DiaChi = input.Address;

        db.Set<NhatKy>().Add(new NhatKy
        {
            TenDangNhap = actor,
            ThaoTac = "Cập nhật hồ sơ khách hàng",
            DoiTuong = $"KH{entity.MaKhachHang}",
            ThoiGian = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        await tx.CommitAsync();

        var currentRoom = await (
            from ct in db.Set<ChiTietPhieuThue>().AsNoTracking()
            join pt in db.Set<PhieuThue>().AsNoTracking() on ct.MaPhieuThue equals pt.MaPhieuThue
            join p in db.Set<Phong>().AsNoTracking() on pt.MaPhong equals p.MaPhong
            where ct.MaKhachHang == entity.MaKhachHang && pt.TinhTrang == ActiveStay
            orderby pt.MaPhieuThue descending
            select p.TenPhong
        ).FirstOrDefaultAsync();

        var lastStay = await (
            from ct in db.Set<ChiTietPhieuThue>().AsNoTracking()
            join pt in db.Set<PhieuThue>().AsNoTracking() on ct.MaPhieuThue equals pt.MaPhieuThue
            where ct.MaKhachHang == entity.MaKhachHang
            select (DateOnly?)pt.NgayBatDauThue
        ).MaxAsync();

        return new GuestDto(
            entity.MaKhachHang, $"KH{entity.MaKhachHang}", entity.HoTen,
            entity.MaLoaiKhach, guestType.TenLoaiKhach, entity.CCCD,
            entity.SoDienThoai, entity.DiaChi, currentRoom, lastStay);
    }

    public async Task<PagedResult<StayHistoryItem>> SearchHistory(string? q, int? guestId, DateOnly? from, DateOnly? to, int page, int pageSize)
    {
        var query = from ct in db.Set<ChiTietPhieuThue>().AsNoTracking()
                    join k in db.Set<KhachHang>().AsNoTracking() on ct.MaKhachHang equals k.MaKhachHang
                    join pt in db.Set<PhieuThue>().AsNoTracking() on ct.MaPhieuThue equals pt.MaPhieuThue
                    join p in db.Set<Phong>().AsNoTracking() on pt.MaPhong equals p.MaPhong
                    join lp in db.Set<LoaiPhong>().AsNoTracking() on pt.MaLoaiPhong equals lp.MaLoaiPhong
                    join cthd in db.Set<ChiTietHoaDon>().AsNoTracking() on pt.MaPhieuThue equals cthd.MaPhieuThue into cthdGroup
                    from cthd in cthdGroup.DefaultIfEmpty()
                    join hd in db.Set<HoaDon>().AsNoTracking() on cthd.MaHoaDon equals hd.MaHoaDon into hdGroup
                    from hd in hdGroup.DefaultIfEmpty()
                    join b in db.Set<PhieuDatPhong>().AsNoTracking() on pt.MaDatPhong equals b.MaDatPhong into bookings
                    from booking in bookings.DefaultIfEmpty()
                    select new { k, pt, p, lp, cthd, hd, booking };

        if (guestId.HasValue)
            query = query.Where(x => x.k.MaKhachHang == guestId.Value);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            int? idMatch = null;
            if (int.TryParse(term, out var num))
                idMatch = num;
            else if (term.StartsWith("KH", StringComparison.OrdinalIgnoreCase) && int.TryParse(term[2..], out var khNum))
                idMatch = khNum;

            query = query.Where(x =>
                (idMatch.HasValue && x.k.MaKhachHang == idMatch.Value) ||
                x.k.HoTen.Contains(term) ||
                x.k.CCCD.Contains(term) ||
                x.k.SoDienThoai.Contains(term));
        }

        if (from.HasValue)
            query = query.Where(x => x.pt.NgayBatDauThue >= from.Value);
        if (to.HasValue)
            query = query.Where(x => x.pt.NgayBatDauThue <= to.Value);

        var total = await query.CountAsync();

        var rawRows = await query
            .OrderByDescending(x => x.pt.NgayBatDauThue)
            .ThenByDescending(x => x.pt.MaPhieuThue)
            .ThenBy(x => x.k.MaKhachHang)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new
            {
                x.pt.MaPhieuThue,
                x.k.MaKhachHang,
                x.k.HoTen,
                x.k.CCCD,
                x.k.SoDienThoai,
                x.p.TenPhong,
                x.lp.TenLoaiPhong,
                x.pt.NgayBatDauThue,
                x.pt.NgayTraDuKien,
                CheckoutAt = x.hd != null ? (DateTime?)x.hd.NgayThanhToan : null,
                x.pt.TinhTrang,
                InvoiceId = x.hd != null ? (int?)x.hd.MaHoaDon : null,
                InvoiceTotal = x.hd != null ? (decimal?)x.hd.TriGia : null,
                RoomTotal = x.cthd != null ? (decimal?)x.cthd.ThanhTien : null,
                Deposit = x.booking == null ? 0m : x.booking.TienDatCoc,
                Services = db.Set<SuDungDichVu>().Where(s => s.MaPhieuThue == x.pt.MaPhieuThue)
                    .Sum(s => (decimal?)s.ThanhTien) ?? 0m
            })
            .ToArrayAsync();

        var rows = rawRows.Select(x => new StayHistoryItem(
            x.MaPhieuThue,
            $"PT{x.MaPhieuThue}",
            x.MaKhachHang,
            $"KH{x.MaKhachHang}",
            x.HoTen,
            x.CCCD,
            x.SoDienThoai,
            x.TenPhong,
            x.TenLoaiPhong,
            x.NgayBatDauThue,
            x.NgayTraDuKien,
            x.CheckoutAt.HasValue ? DateOnly.FromDateTime(x.CheckoutAt.Value) : null,
            x.TinhTrang,
            x.InvoiceId,
            x.InvoiceTotal,
            x.RoomTotal,
            x.InvoiceId.HasValue ? "Đã thanh toán" : "Chưa thanh toán",
            x.RoomTotal + x.Services - x.Deposit)).ToArray();

        return new(rows, total, page, pageSize);
    }
}
