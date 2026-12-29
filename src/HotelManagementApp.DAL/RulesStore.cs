using HotelManagementApp.BUS;
using HotelManagementApp.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementApp.DAL;

public sealed class RulesStore(HotelDbContext db) : IRulesStore
{
    private const string ActiveStay = "Đang thuê";
    private const string PendingReservation = "Chưa nhận phòng";

    public async Task<RulesSnapshotDto> GetRules(DateOnly today)
    {
        var roomTypes = await new RoomStore(db).RoomTypesAt(today);

        var guestTypes = await db.Set<LoaiKhach>().AsNoTracking()
            .OrderBy(t => t.MaLoaiKhach)
            .Select(t => new GuestTypeDto(t.MaLoaiKhach, t.TenLoaiKhach, t.HeSo, t.TrangThai))
            .ToArrayAsync();

        var maxParam = await db.Set<ThamSo>().AsNoTracking()
            .SingleOrDefaultAsync(t => t.TenThamSo == "SoKhachToiDa");
        var maxGuests = maxParam is null ? 3 : Math.Max(1, (int)maxParam.GiaTri);

        var surcharges = await db.Set<PhuThu>().AsNoTracking()
            .OrderBy(p => p.KhachThu)
            .ThenByDescending(p => p.NgayApDung)
            .Select(p => new SurchargeDto(
                p.KhachThu,
                p.TiLePhuThu,
                Math.Round(p.TiLePhuThu * 100m, 2),
                p.NgayApDung,
                p.NgayApDung <= today))
            .ToArrayAsync();

        var current = new HashSet<int>();
        for (var i = 0; i < surcharges.Length; i++)
        {
            var row = surcharges[i];
            if (row.IsEffective && row.GuestOrder <= maxGuests && current.Add(row.GuestOrder))
                surcharges[i] = row with { IsCurrent = true };
        }
        return new(roomTypes, guestTypes, maxGuests, surcharges);
    }

    public async Task<RoomTypeDto> CreateRoomType(string actor, RoomTypeInput input, DateOnly today)
    {
        var existing = await db.Set<LoaiPhong>().AsNoTracking().Select(t => t.TenLoaiPhong).ToListAsync();
        if (existing.Any(n => string.Equals(n, input.Name, StringComparison.OrdinalIgnoreCase)))
            throw new ValidationError($"Loại phòng '{input.Name}' đã tồn tại.");

        if (input.NextDate.HasValue && input.NextDate.Value <= today)
            throw new ValidationError("Ngày đổi giá kế tiếp phải sau ngày áp dụng hiện tại.");

        var entity = new LoaiPhong
        {
            TenLoaiPhong = input.Name,
            DonGia = input.Price,
            TrangThai = RulesService.RoomTypeActive,
            NgayApDungDonGia = today,
            DonGiaKeTiep = input.NextPrice,
            NgayDoiGia = input.NextDate
        };
        db.Set<LoaiPhong>().Add(entity);
        await Log(actor, "Thêm loại phòng", $"Loại {entity.TenLoaiPhong} ({entity.DonGia:N0} đ)");
        return ToDto(entity);
    }

    public async Task<RoomTypeDto> UpdateRoomType(string actor, int id, RoomTypeInput input, DateOnly today)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var entity = await db.Set<LoaiPhong>()
            .FromSqlInterpolated($"SELECT * FROM LOAIPHONG WITH (XLOCK, HOLDLOCK) WHERE MaLoaiPhong = {id}")
            .SingleOrDefaultAsync() ?? throw new ValidationError("Không tìm thấy loại phòng.");
        var current = RoomStore.TypeAt(entity, today);
        if (input.Name == current.Name && input.Price == current.Price && input.Status == current.Status &&
            input.NextPrice == current.NextPrice && input.NextDate == current.NextDate)
            throw new NoChanges();

        var otherNames = await db.Set<LoaiPhong>().AsNoTracking()
            .Where(t => t.MaLoaiPhong != id)
            .Select(t => t.TenLoaiPhong)
            .ToListAsync();
        if (otherNames.Any(n => string.Equals(n, input.Name, StringComparison.OrdinalIgnoreCase)))
            throw new ValidationError($"Loại phòng '{input.Name}' đã tồn tại.");

        if (input.Status == RulesService.RoomTypeInactive && entity.TrangThai != RulesService.RoomTypeInactive)
        {
            var roomIds = await db.Set<Phong>().AsNoTracking()
                .Where(p => p.MaLoaiPhong == id)
                .Select(p => p.MaPhong)
                .ToArrayAsync();

            if (roomIds.Length > 0)
            {
                var hasActiveStay = await db.Set<PhieuThue>().AsNoTracking()
                    .AnyAsync(s => roomIds.Contains(s.MaPhong) && s.TinhTrang == ActiveStay);
                var hasPendingBooking = await db.Set<PhieuDatPhong>().AsNoTracking()
                    .AnyAsync(b => roomIds.Contains(b.MaPhong) && b.TrangThai == PendingReservation);
                if (hasActiveStay || hasPendingBooking)
                    throw new ValidationError("Không thể ngừng áp dụng loại phòng đang có lượt thuê mở hoặc phiếu đặt chưa nhận.");
            }
        }

        if (input.NextDate <= today)
            throw new ValidationError("Ngày đổi giá kế tiếp phải sau hôm nay. Để đổi ngay, hãy sửa đơn giá hiện tại.");

        entity.DonGia = input.Price;
        entity.NgayApDungDonGia = input.Price == current.Price ? current.EffectiveDate : today;

        entity.TenLoaiPhong = input.Name;
        entity.TrangThai = input.Status ?? entity.TrangThai;
        entity.DonGiaKeTiep = input.NextPrice;
        entity.NgayDoiGia = input.NextDate;

        await Log(actor, "Cập nhật loại phòng và giá", $"Loại {entity.TenLoaiPhong} ({entity.DonGia:N0} đ)");
        await tx.CommitAsync();
        return ToDto(entity);
    }

    public async Task<GuestTypeDto> CreateGuestType(string actor, GuestTypeInput input)
    {
        var existing = await db.Set<LoaiKhach>().AsNoTracking().Select(t => t.TenLoaiKhach).ToListAsync();
        if (existing.Any(n => string.Equals(n, input.Name, StringComparison.OrdinalIgnoreCase)))
            throw new ValidationError($"Loại khách '{input.Name}' đã tồn tại.");

        var entity = new LoaiKhach
        {
            TenLoaiKhach = input.Name,
            HeSo = input.Coefficient,
            TrangThai = RulesService.GuestTypeActive
        };
        db.Set<LoaiKhach>().Add(entity);
        await Log(actor, "Thêm loại khách", $"{entity.TenLoaiKhach} (×{entity.HeSo})");
        return new GuestTypeDto(entity.MaLoaiKhach, entity.TenLoaiKhach, entity.HeSo, entity.TrangThai);
    }

    public async Task<GuestTypeDto> UpdateGuestType(string actor, int id, GuestTypeInput input)
    {
        var entity = await db.Set<LoaiKhach>().FindAsync(id)
            ?? throw new ValidationError("Không tìm thấy loại khách.");

        var otherNames = await db.Set<LoaiKhach>().AsNoTracking()
            .Where(t => t.MaLoaiKhach != id)
            .Select(t => t.TenLoaiKhach)
            .ToListAsync();
        if (otherNames.Any(n => string.Equals(n, input.Name, StringComparison.OrdinalIgnoreCase)))
            throw new ValidationError($"Loại khách '{input.Name}' đã tồn tại.");

        if (entity.TenLoaiKhach == input.Name && entity.HeSo == input.Coefficient && entity.TrangThai == input.Status)
            throw new NoChanges();
        entity.TenLoaiKhach = input.Name;
        entity.HeSo = input.Coefficient;
        entity.TrangThai = input.Status ?? entity.TrangThai;

        await Log(actor, "Cập nhật loại khách", $"{entity.TenLoaiKhach} (×{entity.HeSo}, {entity.TrangThai})");
        return new GuestTypeDto(entity.MaLoaiKhach, entity.TenLoaiKhach, entity.HeSo, entity.TrangThai);
    }

    public async Task<int> UpdateMaxGuests(string actor, int maxGuests)
    {
        var param = await db.Set<ThamSo>().FindAsync("SoKhachToiDa");
        if (param?.GiaTri == maxGuests) throw new NoChanges();
        if (param is null)
            db.Set<ThamSo>().Add(new ThamSo { TenThamSo = "SoKhachToiDa", GiaTri = maxGuests });
        else
            param.GiaTri = maxGuests;

        await Log(actor, "Cập nhật số khách tối đa", $"{maxGuests} khách/phòng");
        return maxGuests;
    }

    public async Task<SurchargeDto[]> SaveSurchargesBatch(string actor, SurchargeBatchItem[] items, DateOnly today)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var limit = await new FrontDeskStore(db).MaxGuestsPerRoom();
        var existing = await db.Set<PhuThu>().FromSqlRaw("SELECT * FROM PHUTHU WITH (UPDLOCK, HOLDLOCK)").ToListAsync();
        var existingByKey = existing.ToDictionary(p => (p.KhachThu, p.NgayApDung));
        var errors = new List<RowError>();

        for (var i = 0; i < items.Length; i++)
        {
            var row = i + 1;
            var item = items[i];
            var key = (item.GuestOrder, item.EffectiveDate);
            if (item.GuestOrder > limit)
                errors.Add(new(row, "guestOrder", $"Thứ tự khách không được vượt quá {limit}."));
            // Compare against the preceding rate, including earlier rows in this batch.
            var previous = existingByKey.Values
                .Where(p => p.KhachThu == item.GuestOrder && p.NgayApDung < item.EffectiveDate)
                .Select(p => (Date: p.NgayApDung, Rate: p.TiLePhuThu * 100m))
                .Concat(items.Where(p => p.GuestOrder == item.GuestOrder && p.EffectiveDate < item.EffectiveDate)
                    .Select(p => (Date: p.EffectiveDate, Rate: p.RatePercent)))
                .OrderBy(p => p.Date).LastOrDefault();
            if (previous.Date != default && previous.Rate == item.RatePercent)
                errors.Add(new(row, "ratePercent", $"Trùng mức phụ thu {item.RatePercent:0.##}% của khách thứ {item.GuestOrder} đã có từ ngày {previous.Date:dd/MM/yyyy}."));
            if (existingByKey.TryGetValue(key, out var found) && found.NgayApDung <= today)
                errors.Add(new(row, "effectiveDate", $"Mức phụ thu khách thứ {item.GuestOrder} ngày {item.EffectiveDate:dd/MM/yyyy} đã có hiệu lực, không thể sửa đổi."));
        }

        if (errors.Count > 0)
            throw new ValidationError("Danh sách phụ thu có lỗi. Toàn bộ lô đã được hoàn tác.", [.. errors]);

        var changed = new List<PhuThu>(items.Length);
        foreach (var item in items)
        {
            var rate = item.RatePercent / 100m;
            if (!existingByKey.TryGetValue((item.GuestOrder, item.EffectiveDate), out var entity))
            {
                entity = new PhuThu { KhachThu = item.GuestOrder, NgayApDung = item.EffectiveDate };
                db.Set<PhuThu>().Add(entity);
            }
            else if (entity.TiLePhuThu == rate) continue;

            entity.TiLePhuThu = rate;
            changed.Add(entity);
        }
        if (changed.Count == 0) throw new NoChanges();
        await Log(actor, "Lưu mức phụ thu", $"{changed.Count} mức phụ thu");
        await tx.CommitAsync();

        return changed.Select(p => new SurchargeDto(
            p.KhachThu, p.TiLePhuThu, p.TiLePhuThu * 100m, p.NgayApDung, p.NgayApDung <= today)
            { IsCurrent = p.NgayApDung == today }).ToArray();
    }

    private async Task Log(string actor, string action, string target)
    {
        db.Set<NhatKy>().Add(new NhatKy
        {
            TenDangNhap = actor,
            ThaoTac = action,
            DoiTuong = target,
            ThoiGian = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
    }

    private static RoomTypeDto ToDto(LoaiPhong t) =>
        new(t.MaLoaiPhong, t.TenLoaiPhong, t.DonGia, t.TrangThai, t.NgayApDungDonGia, t.DonGiaKeTiep, t.NgayDoiGia);
}

