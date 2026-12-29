using HotelManagementApp.BUS;
using HotelManagementApp.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementApp.DAL;

public sealed class RoomStore(HotelDbContext db) : IRoomStore
{
    private const string ActiveType = "Đang áp dụng";
    private const string Available = "Trống";
    private const string PendingReservation = "Chưa nhận phòng";
    private const string ActiveStay = "Đang thuê";

    public Task<RoomTypeDto[]> RoomTypes() => RoomTypesAt(RoomService.TodayVietnam());

    internal async Task<RoomTypeDto[]> RoomTypesAt(DateOnly today)
    {
        var types = await db.Set<LoaiPhong>().AsNoTracking().OrderBy(t => t.MaLoaiPhong).ToArrayAsync();
        return types.Select(t => TypeAt(t, today)).ToArray();
    }

    internal static RoomTypeDto TypeAt(LoaiPhong t, DateOnly today) =>
        t.DonGiaKeTiep is decimal next && t.NgayDoiGia is DateOnly due && due <= today
            ? new(t.MaLoaiPhong, t.TenLoaiPhong, next, t.TrangThai, due, null, null)
            : new(t.MaLoaiPhong, t.TenLoaiPhong, t.DonGia, t.TrangThai, t.NgayApDungDonGia, t.DonGiaKeTiep, t.NgayDoiGia);

    public async Task<RoomItem[]> QueryRooms(RoomQuery query, DateOnly today)
    {
        var rooms = await (
            from p in db.Set<Phong>().AsNoTracking()
            join t in db.Set<LoaiPhong>().AsNoTracking() on p.MaLoaiPhong equals t.MaLoaiPhong
            orderby p.TenPhong
            select new { p, t }
        ).ToArrayAsync();

        var bookings = await db.Set<PhieuDatPhong>().AsNoTracking()
            .Where(b => b.TrangThai == PendingReservation)
            .Select(b => new ScheduleEntry(b.MaDatPhong, b.MaPhong, b.NgayNhanDuKien, b.NgayTraDuKien, false))
            .ToArrayAsync();

        var stays = await db.Set<PhieuThue>().AsNoTracking()
            .Where(s => s.TinhTrang == ActiveStay)
            .Select(s => new ScheduleEntry(s.MaPhieuThue, s.MaPhong, s.NgayBatDauThue, s.NgayTraDuKien, true))
            .ToArrayAsync();

        var schedule = bookings.Concat(stays).ToArray();
        var rangeStart = query.Start ?? today;
        var rangeEnd = query.End ?? today.AddDays(1);
        var priceDate = query.Start ?? today;
        var numberFilter = query.Number?.Trim();
        var typeFilter = query.Type?.Trim();
        var statusFilter = query.Status?.Trim();

        var result = new List<RoomItem>(rooms.Length);
        foreach (var item in rooms)
        {
            var price = ScheduleRules.EffectivePrice(item.t.DonGia, item.t.DonGiaKeTiep, item.t.NgayDoiGia, priceDate);
            var nowStatus = ScheduleRules.ComputeRoomStatus(item.p.TinhTrang, schedule, item.p.MaPhong, today, today.AddDays(1), today);
            var periodStatus = ScheduleRules.ComputeRoomStatus(item.p.TinhTrang, schedule, item.p.MaPhong, rangeStart, rangeEnd, today);

            if (!string.IsNullOrEmpty(numberFilter) &&
                !item.p.TenPhong.Contains(numberFilter, StringComparison.OrdinalIgnoreCase))
                continue;
            if (!string.IsNullOrEmpty(typeFilter) &&
                !string.Equals(item.t.TenLoaiPhong, typeFilter, StringComparison.OrdinalIgnoreCase))
                continue;
            if (!string.IsNullOrEmpty(statusFilter) &&
                !string.Equals(periodStatus, statusFilter, StringComparison.OrdinalIgnoreCase))
                continue;
            if (query.MinPrice.HasValue && price < query.MinPrice.Value)
                continue;
            if (query.MaxPrice.HasValue && price > query.MaxPrice.Value)
                continue;

            result.Add(new RoomItem(
                item.p.MaPhong,
                item.p.TenPhong,
                item.t.TenLoaiPhong,
                item.p.MaLoaiPhong,
                price,
                periodStatus,
                nowStatus,
                item.p.GhiChu,
                item.p.CleaningStartedAt,
                item.p.CleaningStartedAt <= DateTimeOffset.UtcNow.AddMinutes(-60)));
        }

        return [.. result];
    }

    public async Task FinishCleaning(string actor, int id, DateTimeOffset? startedAt)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        // Match the checkout timestamp too: an old tab must never release a later cleaning cycle.
        var updated = await db.Set<Phong>()
            .Where(p => p.MaPhong == id && p.TinhTrang == "Đang dọn dẹp" && p.CleaningStartedAt == startedAt)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.TinhTrang, Available)
                .SetProperty(p => p.CleaningStartedAt, (DateTimeOffset?)null));
        if (updated != 1)
            throw new ConflictError("Trạng thái phòng đã thay đổi. Hãy mở lại phòng để kiểm tra.");
        var number = await db.Set<Phong>().Where(p => p.MaPhong == id).Select(p => p.TenPhong).SingleAsync();
        db.Set<NhatKy>().Add(new NhatKy
        {
            TenDangNhap = actor, ThaoTac = "Xác nhận đã dọn xong", DoiTuong = $"Phòng {number}",
            ThoiGian = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    public async Task<RoomItem[]> CreateBatch(string actor, RoomBatchItem[] items, DateOnly today)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var types = await db.Set<LoaiPhong>()
            .FromSqlRaw("SELECT * FROM LOAIPHONG WITH (HOLDLOCK)").AsNoTracking()
            .ToDictionaryAsync(t => t.MaLoaiPhong);
        var existingNames = (await db.Set<Phong>().AsNoTracking()
            .Select(p => p.TenPhong).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var errors = new List<RowError>();
        var entities = new List<Phong>(items.Length);

        for (var i = 0; i < items.Length; i++)
        {
            var row = i + 1;
            var item = items[i];
            if (existingNames.Contains(item.Number))
                errors.Add(new(row, "number", $"Số phòng '{item.Number}' đã tồn tại trong CSDL."));

            if (!types.TryGetValue(item.RoomTypeId, out var roomType))
                errors.Add(new(row, "roomTypeId", "Loại phòng không tồn tại."));
            else if (roomType.TrangThai != ActiveType)
                errors.Add(new(row, "roomTypeId", $"Loại phòng '{roomType.TenLoaiPhong}' đã ngừng áp dụng."));

            entities.Add(new Phong
            {
                TenPhong = item.Number,
                MaLoaiPhong = item.RoomTypeId,
                GhiChu = item.Note,
                TinhTrang = Available
            });
        }

        if (errors.Count > 0)
        {
            throw new ValidationError("Danh mục phòng có lỗi. Toàn bộ lô đã được hoàn tác.", [.. errors]);
        }

        db.Set<Phong>().AddRange(entities);
        db.Set<NhatKy>().Add(new NhatKy
        {
            TenDangNhap = actor,
            ThaoTac = "Lập danh mục phòng",
            DoiTuong = NhatKy.Summary($"{entities.Count} phòng · {string.Join(", ", entities.Select(e => e.TenPhong).Take(10))}"),
            ThoiGian = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
        await tx.CommitAsync();

        return entities.Select(e =>
        {
            var t = types[e.MaLoaiPhong];
            var price = ScheduleRules.EffectivePrice(t.DonGia, t.DonGiaKeTiep, t.NgayDoiGia, today);
            return new RoomItem(e.MaPhong, e.TenPhong, t.TenLoaiPhong, e.MaLoaiPhong, price, "available", "available", e.GhiChu);
        }).ToArray();
    }
}

