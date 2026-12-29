using Microsoft.Extensions.Logging;
using Microsoft.Data.SqlClient;
using System.Globalization;
using HotelManagementApp.BUS;
using HotelManagementApp.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementApp.DAL;

public sealed class FrontDeskStore(HotelDbContext db, ILogger<FrontDeskStore>? logger = null) : IFrontDeskStore
{
    private const string PendingReservation = "Chưa nhận phòng";
    private const string ReceivedReservation = "Đã nhận";
    private const string ActiveStay = "Đang thuê";
    private const string CleaningRoom = "Đang dọn dẹp";
    private const string ActiveGuestType = "Đang nhận";

    public async Task<int> MaxGuestsPerRoom()
    {
        var parameters = db.Set<ThamSo>();
        var query = db.Database.CurrentTransaction is null
            ? parameters.AsQueryable()
            : parameters.FromSqlRaw("SELECT * FROM THAMSO WITH (HOLDLOCK)");
        var param = await query.AsNoTracking()
            .SingleOrDefaultAsync(t => t.TenThamSo == "SoKhachToiDa");
        return param is null ? 3 : Math.Max(1, (int)param.GiaTri);
    }

    public async Task<ReservationDto[]> ListReservations()
    {
        var rows = await (
            from b in db.Set<PhieuDatPhong>().AsNoTracking()
            join p in db.Set<Phong>().AsNoTracking() on b.MaPhong equals p.MaPhong
            join lp in db.Set<LoaiPhong>().AsNoTracking() on p.MaLoaiPhong equals lp.MaLoaiPhong
            join k in db.Set<KhachHang>().AsNoTracking() on b.MaKhachHang equals k.MaKhachHang
            join lk in db.Set<LoaiKhach>().AsNoTracking() on k.MaLoaiKhach equals lk.MaLoaiKhach
            orderby b.MaDatPhong descending
            select new { b, p, lp, k, lk }
        ).ToArrayAsync();

        return rows.Select(x => new ReservationDto(
            x.b.MaDatPhong,
            x.b.MaPhong,
            x.p.TenPhong,
            x.lp.TenLoaiPhong,
            x.k.MaKhachHang,
            $"KH{x.k.MaKhachHang}",
            new GuestDto(x.k.MaKhachHang, $"KH{x.k.MaKhachHang}", x.k.HoTen, x.k.MaLoaiKhach,
                x.lk.TenLoaiKhach, x.k.CCCD, x.k.SoDienThoai, x.k.DiaChi, null, null),
            x.b.SoKhachDuKien,
            x.b.NgayNhanDuKien,
            x.b.NgayTraDuKien,
            DateOnly.FromDateTime(RoomService.VietnamTime(x.b.NgayLap)),
            x.b.TienDatCoc,
            x.b.GhiChu,
            x.b.TrangThai)).ToArray();
    }

    public Task<StayDto[]> ListStays() => LoadStays(null);

    private async Task<StayDto[]> LoadStays(int[]? ids)
    {
        var query = db.Set<PhieuThue>().AsNoTracking();
        if (ids != null) query = query.Where(x => ids.Contains(x.MaPhieuThue));
        var stays = await (
            from pt in query
            join p in db.Set<Phong>().AsNoTracking() on pt.MaPhong equals p.MaPhong
            join lp in db.Set<LoaiPhong>().AsNoTracking() on pt.MaLoaiPhong equals lp.MaLoaiPhong
            join b in db.Set<PhieuDatPhong>().AsNoTracking() on pt.MaDatPhong equals b.MaDatPhong into bg
            from b in bg.DefaultIfEmpty()
            where pt.TinhTrang == ActiveStay
            orderby pt.MaPhieuThue descending
            select new { pt, p, lp, Deposit = b != null ? b.TienDatCoc : 0m }
        ).ToArrayAsync();

        var stayIds = stays.Select(s => s.pt.MaPhieuThue).ToArray();
        var details = stayIds.Length == 0
            ? []
            : await (
                from ct in db.Set<ChiTietPhieuThue>().AsNoTracking()
                join k in db.Set<KhachHang>().AsNoTracking() on ct.MaKhachHang equals k.MaKhachHang
                join lk in db.Set<LoaiKhach>().AsNoTracking() on k.MaLoaiKhach equals lk.MaLoaiKhach
                where stayIds.Contains(ct.MaPhieuThue)
                orderby k.MaKhachHang
                select new { ct.MaPhieuThue, k, lk }
            ).ToArrayAsync();

        var byStay = details.GroupBy(d => d.MaPhieuThue)
            .ToDictionary(g => g.Key, g => g.Select(d => new StayGuestDto(
                d.k.MaKhachHang, $"KH{d.k.MaKhachHang}", d.k.HoTen,
                d.k.MaLoaiKhach, d.lk.TenLoaiKhach, d.k.CCCD,
                d.k.SoDienThoai, d.k.DiaChi ?? "")).ToArray());

        return stays.Select(s => new StayDto(
            s.pt.MaPhieuThue,
            $"PT{s.pt.MaPhieuThue}",
            s.pt.MaPhong,
            s.p.TenPhong,
            s.lp.TenLoaiPhong,
            s.pt.NgayBatDauThue,
            s.pt.NgayTraDuKien,
            s.pt.DonGiaPhong,
            s.pt.TinhTrang,
            s.pt.MaDatPhong,
            s.Deposit,
            byStay.GetValueOrDefault(s.pt.MaPhieuThue, []))).ToArray();
    }

    public Task<ReservationDto> CreateReservation(string actor, ReservationInput input, DateOnly today) =>
        InTransaction(nameof(CreateReservation), async () =>
        {
            var room = await LockRoom(input.RoomId)
                ?? throw new ValidationError("Không tìm thấy phòng đã chọn.", [new(1, "roomId", "Phòng không tồn tại.")]);

            await ValidateRoomAndCount(room, input.Count);
            if (input.Start == today && room.TinhTrang == CleaningRoom)
                throw new ConflictError($"Phòng {room.TenPhong} đang dọn dẹp hôm nay.");

            var schedule = await LoadSchedule([room.MaPhong]);
            var conflict = ScheduleRules.FindConflict(schedule, room.MaPhong, input.Start, input.End, null, today);
            if (conflict is not null)
                throw new ConflictError(FormatConflict(room.TenPhong, conflict));

            var guest = await ResolveGuest(
                input.Guest.Name,
                input.Guest.GuestTypeId,
                input.Guest.Document,
                input.Guest.Phone,
                input.Guest.Address);

            var entity = new PhieuDatPhong
            {
                MaKhachHang = guest.MaKhachHang,
                MaPhong = room.MaPhong,
                SoKhachDuKien = input.Count,
                NgayNhanDuKien = input.Start,
                NgayTraDuKien = input.End,
                NgayLap = DateTime.UtcNow,
                TienDatCoc = input.Deposit,
                GhiChu = input.Note,
                TrangThai = PendingReservation
            };
            db.Set<PhieuDatPhong>().Add(entity);
            await db.SaveChangesAsync();

            db.Set<NhatKy>().Add(new NhatKy
            {
                TenDangNhap = actor,
                ThaoTac = "Lập phiếu đặt phòng",
                DoiTuong = $"DP#{entity.MaDatPhong} · Phòng {room.TenPhong}",
                ThoiGian = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            return await LoadReservationDto(entity.MaDatPhong);
        });

    public Task<ReservationDto> UpdateReservation(string actor, int id, ReservationInput input, DateOnly today) =>
        InTransaction(nameof(UpdateReservation), async () =>
        {
            var existing = await db.Set<PhieuDatPhong>().AsNoTracking()
                .SingleOrDefaultAsync(b => b.MaDatPhong == id)
                ?? throw new ValidationError("Không tìm thấy phiếu đặt phòng.");

            // Lock rooms in ascending MaPhong order to avoid deadlocks when switching rooms
            var lockIds = new[] { existing.MaPhong, input.RoomId }.Distinct().Order().ToArray();
            var lockedRooms = new Dictionary<int, Phong>();
            foreach (var roomId in lockIds)
            {
                var r = await LockRoom(roomId);
                if (r is not null) lockedRooms[roomId] = r;
            }

            if (!lockedRooms.TryGetValue(input.RoomId, out var targetRoom))
                throw new ValidationError("Không tìm thấy phòng đã chọn.", [new(1, "roomId", "Phòng không tồn tại.")]);

            var entity = await db.Set<PhieuDatPhong>().SingleAsync(b => b.MaDatPhong == id);
            if (existing.MaPhong != entity.MaPhong)
                throw new ConflictError("Phòng trên phiếu đặt đã thay đổi. Hãy tải lại phiếu.");
            if (entity.TrangThai != PendingReservation)
                throw new ValidationError("Phiếu đặt đã nhận phòng hoặc đã hủy, không thể sửa.");
            if (entity.NgayNhanDuKien < today)
                throw new ValidationError("Phiếu đặt đã quá ngày nhận dự kiến, không thể sửa.");

            await ValidateRoomAndCount(targetRoom, input.Count);
            if (input.Start == today && targetRoom.TinhTrang == CleaningRoom)
                throw new ConflictError($"Phòng {targetRoom.TenPhong} đang dọn dẹp hôm nay.");

            var schedule = await LoadSchedule([targetRoom.MaPhong]);
            var conflict = ScheduleRules.FindConflict(schedule, targetRoom.MaPhong, input.Start, input.End, id, today);
            if (conflict is not null)
                throw new ConflictError(FormatConflict(targetRoom.TenPhong, conflict));

            var guest = await ResolveGuest(
                input.Guest.Name,
                input.Guest.GuestTypeId,
                input.Guest.Document,
                input.Guest.Phone,
                input.Guest.Address);

            entity.MaKhachHang = guest.MaKhachHang;
            entity.MaPhong = targetRoom.MaPhong;
            entity.SoKhachDuKien = input.Count;
            entity.NgayNhanDuKien = input.Start;
            entity.NgayTraDuKien = input.End;
            entity.TienDatCoc = input.Deposit;
            entity.GhiChu = input.Note;

            db.Set<NhatKy>().Add(new NhatKy
            {
                TenDangNhap = actor,
                ThaoTac = "Sửa phiếu đặt phòng",
                DoiTuong = $"DP#{entity.MaDatPhong} · Phòng {targetRoom.TenPhong}",
                ThoiGian = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            return await LoadReservationDto(entity.MaDatPhong);
        });

    public Task<StayDto> CheckIn(string actor, StayInput input, DateOnly today) =>
        InTransaction(nameof(CheckIn), async () =>
        {
            var room = await LockRoom(input.RoomId)
                ?? throw new ValidationError("Không tìm thấy phòng đã chọn.", [new(1, "roomId", "Phòng không tồn tại.")]);

            if (room.TinhTrang == CleaningRoom)
                throw new ConflictError($"Phòng {room.TenPhong} đang dọn dẹp, chưa thể nhận khách.");
            if (room.TinhTrang == ActiveStay)
                throw new ConflictError($"Phòng {room.TenPhong} đang có khách thuê.");

            PhieuDatPhong? reservation = null;
            if (input.ReservationId.HasValue)
            {
                reservation = await db.Set<PhieuDatPhong>()
                    .SingleOrDefaultAsync(b => b.MaDatPhong == input.ReservationId.Value)
                    ?? throw new ValidationError("Không tìm thấy phiếu đặt phòng nguồn.");
                if (reservation.TrangThai != PendingReservation)
                    throw new ConflictError("Phiếu đặt phòng này đã được nhận hoặc đã hủy.");
                if (reservation.NgayNhanDuKien > today)
                    throw new ConflictError("Chưa đến ngày nhận phòng theo phiếu đặt.");
                if (reservation.MaPhong != room.MaPhong)
                    throw new ValidationError("Phòng nhận không khớp với phiếu đặt nguồn.");
                if (await db.Set<PhieuThue>().AnyAsync(s => s.MaDatPhong == reservation.MaDatPhong))
                    throw new ConflictError("Phiếu đặt này đã được liên kết với một phiếu thuê khác.");
            }

            var schedule = await LoadSchedule([room.MaPhong]);
            var conflict = ScheduleRules.FindConflict(schedule, room.MaPhong, input.Start, input.End, input.ReservationId, today);
            if (conflict is not null)
                throw new ConflictError(FormatConflict(room.TenPhong, conflict));

            var roomType = await ValidateRoomAndCount(room, input.Guests.Length);
            var lockedPrice = ScheduleRules.EffectivePrice(
                roomType.DonGia, roomType.DonGiaKeTiep, roomType.NgayDoiGia, input.Start);

            var guests = new List<KhachHang>(input.Guests.Length);
            foreach (var g in input.Guests)
                guests.Add(await ResolveGuest(g.Name, g.GuestTypeId, g.Document, g.Phone, g.Address));

            var stay = new PhieuThue
            {
                MaPhong = room.MaPhong,
                NgayBatDauThue = input.Start,
                NgayTraDuKien = input.End,
                MaDatPhong = reservation?.MaDatPhong,
                TinhTrang = ActiveStay,
                DonGiaPhong = lockedPrice,
                MaLoaiPhong = room.MaLoaiPhong
            };
            db.Set<PhieuThue>().Add(stay);
            await db.SaveChangesAsync();

            foreach (var g in guests)
            {
                db.Set<ChiTietPhieuThue>().Add(new ChiTietPhieuThue
                {
                    MaPhieuThue = stay.MaPhieuThue,
                    MaKhachHang = g.MaKhachHang
                });
            }

            if (reservation is not null)
                reservation.TrangThai = ReceivedReservation;

            room.TinhTrang = ActiveStay;
            db.Set<NhatKy>().Add(new NhatKy
            {
                TenDangNhap = actor,
                ThaoTac = reservation is null ? "Nhận phòng trực tiếp" : "Nhận phòng từ phiếu đặt",
                DoiTuong = $"PT{stay.MaPhieuThue} · Phòng {room.TenPhong}",
                ThoiGian = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            return (await LoadStays([stay.MaPhieuThue])).Single();
        });

    public async Task<ExcelImportPreview> PreviewExcel(ExcelStayRow[] rows, DateOnly today)
    {
        var maxGuests = await MaxGuestsPerRoom();
        var roomsByNumber = (await db.Set<Phong>().AsNoTracking().ToListAsync())
            .ToDictionary(p => p.TenPhong, StringComparer.OrdinalIgnoreCase);
        var guestTypesByName = (await db.Set<LoaiKhach>().AsNoTracking().ToListAsync())
            .ToDictionary(t => t.TenLoaiKhach, StringComparer.OrdinalIgnoreCase);
        var allSchedule = await LoadSchedule(null);

        var roomTypes = await db.Set<LoaiPhong>().AsNoTracking().ToDictionaryAsync(t => t.MaLoaiPhong);
        return EvaluateExcel(rows, today, maxGuests, roomsByNumber, guestTypesByName, allSchedule, roomTypes);
    }

    public Task<StayDto[]> CommitExcel(string actor, ExcelStayRow[] rows, DateOnly today) =>
        InTransaction(nameof(CommitExcel), async () =>
        {
            var roomNumbers = rows
                .Select(r => ScheduleRules.Normalize(r.RoomNumber))
                .Where(n => n.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var matchedIds = await db.Set<Phong>().AsNoTracking()
                .Where(p => roomNumbers.Contains(p.TenPhong))
                .Select(p => p.MaPhong)
                .ToListAsync();

            var lockedRooms = new Dictionary<string, Phong>(StringComparer.OrdinalIgnoreCase);
            foreach (var roomId in matchedIds.Distinct().Order())
            {
                var locked = await LockRoom(roomId);
                if (locked is not null)
                    lockedRooms[locked.TenPhong] = locked;
            }

            var guestTypesByName = (await db.Set<LoaiKhach>().AsNoTracking().ToListAsync())
                .ToDictionary(t => t.TenLoaiKhach, StringComparer.OrdinalIgnoreCase);
            var schedule = await LoadSchedule(matchedIds);

            var maxGuests = await MaxGuestsPerRoom();
            var roomTypes = await LockedRoomTypes().ToDictionaryAsync(t => t.MaLoaiPhong);
            var preview = EvaluateExcel(rows, today, maxGuests, lockedRooms, guestTypesByName, schedule, roomTypes);
            if (!preview.Valid)
                throw new ValidationError("Tệp Excel còn dòng lỗi hoặc xung đột lịch. Toàn bộ lô chưa được lưu.", preview.Errors);

            var createdIds = new List<int>(preview.Groups.Length);

            foreach (var group in preview.Groups)
            {
                var room = lockedRooms[group.RoomNumber];
                var roomType = roomTypes[room.MaLoaiPhong];
                var startDate = group.StartDate!.Value;
                var lockedPrice = ScheduleRules.EffectivePrice(
                    roomType.DonGia, roomType.DonGiaKeTiep, roomType.NgayDoiGia, startDate);

                var stay = new PhieuThue
                {
                    MaPhong = room.MaPhong,
                    NgayBatDauThue = startDate,
                    NgayTraDuKien = group.ExpectedEndDate,
                    MaDatPhong = null,
                    TinhTrang = ActiveStay,
                    DonGiaPhong = lockedPrice,
                    MaLoaiPhong = room.MaLoaiPhong
                };
                db.Set<PhieuThue>().Add(stay);
                await db.SaveChangesAsync();

                foreach (var g in group.Guests)
                {
                    var guest = await ResolveGuest(g.Name, g.GuestTypeId, g.Document, g.Phone, g.Address);
                    db.Set<ChiTietPhieuThue>().Add(new ChiTietPhieuThue
                    {
                        MaPhieuThue = stay.MaPhieuThue,
                        MaKhachHang = guest.MaKhachHang
                    });
                }

                room.TinhTrang = ActiveStay;
                createdIds.Add(stay.MaPhieuThue);
            }

            db.Set<NhatKy>().Add(new NhatKy
            {
                TenDangNhap = actor,
                ThaoTac = "Nhập phiếu thuê từ Excel",
                DoiTuong = NhatKy.Summary($"{createdIds.Count} phiếu thuê ({string.Join(", ", createdIds.Select(id => $"PT{id}"))})"),
                ThoiGian = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            return await LoadStays([.. createdIds]);
        });

    private static ExcelImportPreview EvaluateExcel(
        ExcelStayRow[] rows,
        DateOnly today,
        int maxGuests,
        Dictionary<string, Phong> roomsByNumber,
        Dictionary<string, LoaiKhach> guestTypesByName,
        ScheduleEntry[] existingSchedule,
        Dictionary<int, LoaiPhong> roomTypes)
    {
        var errors = new List<RowError>();
        var parsedRows = new List<(ExcelStayRow Raw, string RoomNumber, DateOnly? Start, DateOnly? End, int GuestTypeId)>();

        foreach (var row in rows)
        {
            var r = row.RowNumber;
            var roomNum = ScheduleRules.Normalize(row.RoomNumber);
            var start = ParseDate(row.StartDate);
            var end = string.IsNullOrWhiteSpace(row.ExpectedEndDate) ? (DateOnly?)null : ParseDate(row.ExpectedEndDate);
            var name = ScheduleRules.Normalize(row.GuestName);
            var typeName = ScheduleRules.Normalize(row.GuestTypeName);
            var doc = row.Document?.Trim() ?? "";
            var phone = row.Phone?.Trim() ?? "";
            var address = ScheduleRules.Normalize(row.Address);

            if (roomNum.Length == 0)
                errors.Add(new(r, "roomNumber", "Thiếu số phòng."));
            else if (!roomsByNumber.ContainsKey(roomNum))
                errors.Add(new(r, "roomNumber", $"Phòng '{roomNum}' không tồn tại trong hệ thống."));

            if (!start.HasValue)
                errors.Add(new(r, "startDate", "Ngày bắt đầu không hợp lệ (dùng YYYY-MM-DD hoặc dd/MM/yyyy)."));
            else if (start.Value > today)
                errors.Add(new(r, "startDate", "Ngày bắt đầu thuê không được ở tương lai."));

            if (!string.IsNullOrWhiteSpace(row.ExpectedEndDate) && !end.HasValue)
                errors.Add(new(r, "expectedEndDate", "Ngày trả dự kiến không hợp lệ."));
            else if (start.HasValue && end.HasValue)
            {
                if (end.Value < start.Value)
                    errors.Add(new(r, "expectedEndDate", "Ngày trả dự kiến không được trước ngày bắt đầu."));
                else if (end.Value <= today)
                    errors.Add(new(r, "expectedEndDate", "Ngày trả dự kiến phải sau hôm nay."));
            }

            if (name.Length is 0 or > 100)
                errors.Add(new(r, "guestName", "Thiếu họ tên khách (1–100 ký tự)."));

            var guestTypeId = 0;
            if (!guestTypesByName.TryGetValue(typeName, out var guestType))
                errors.Add(new(r, "guestTypeName", $"Loại khách '{typeName}' không tồn tại."));
            else if (guestType.TrangThai != ActiveGuestType)
                errors.Add(new(r, "guestTypeName", $"Loại khách '{typeName}' đã ngừng nhận."));
            else
                guestTypeId = guestType.MaLoaiKhach;

            if (!ScheduleRules.IsValidDocument(doc))
                errors.Add(new(r, "document", ScheduleRules.DocumentHint));
            if (!ScheduleRules.IsValidPhone(phone))
                errors.Add(new(r, "phone", ScheduleRules.PhoneHint));
            if (address.Length is 0 or > 255)
                errors.Add(new(r, "address", "Thiếu địa chỉ khách."));

            parsedRows.Add((row with
            {
                RoomNumber = roomNum,
                GuestName = name,
                GuestTypeName = typeName,
                Document = doc,
                Phone = phone,
                Address = address
            }, roomNum, start, end, guestTypeId));
        }

        var groups = new List<ExcelStayGroupPreview>();
        var batchRoomSeen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var grp in parsedRows.GroupBy(x => (Room: x.RoomNumber.ToUpperInvariant(), x.Start)))
        {
            var items = grp.ToList();
            var first = items[0];
            var rowNums = items.Select(x => x.Raw.RowNumber).ToArray();
            var hasRoom = roomsByNumber.TryGetValue(first.RoomNumber, out var room);

            // Check consistent expected end date within the same group
            var distinctEnds = items.Select(x => x.End).Where(x => x.HasValue).Distinct().ToArray();
            if (distinctEnds.Length > 1)
                errors.Add(new(rowNums[0], "expectedEndDate", $"Phòng {first.RoomNumber} có nhiều ngày trả dự kiến khác nhau trong cùng lô."));

            if (items.Count > maxGuests)
            {
                foreach (var extra in items.Skip(maxGuests))
                    errors.Add(new(extra.Raw.RowNumber, "guests", $"Phòng {first.RoomNumber} vượt giới hạn {maxGuests} khách mỗi phòng."));
            }

            var seenDocs = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in items)
            {
                if (item.Raw.Document.Length > 0)
                {
                    if (seenDocs.TryGetValue(item.Raw.Document, out var dupRow))
                        errors.Add(new(item.Raw.RowNumber, "document", $"Giấy tờ '{item.Raw.Document}' trùng với dòng {dupRow} trong cùng phòng."));
                    else
                        seenDocs[item.Raw.Document] = item.Raw.RowNumber;
                }
            }

            if (hasRoom && room is not null)
            {
                if (!batchRoomSeen.Add(room.TenPhong))
                    errors.Add(new(rowNums[0], "roomNumber", $"Phòng {room.TenPhong} xuất hiện nhiều lượt thuê khác ngày trong cùng lô Excel."));
                else if (roomTypes[room.MaLoaiPhong].TrangThai != RulesService.RoomTypeActive)
                    errors.Add(new(rowNums[0], "roomNumber", $"Loại phòng của phòng {room.TenPhong} đã ngừng áp dụng."));
                else if (room.TinhTrang == CleaningRoom)
                    errors.Add(new(rowNums[0], "roomNumber", $"Phòng {room.TenPhong} đang dọn dẹp."));
                else if (room.TinhTrang == ActiveStay)
                    errors.Add(new(rowNums[0], "roomNumber", $"Phòng {room.TenPhong} đang có khách thuê."));
                else if (first.Start.HasValue)
                {
                    var expectedEnd = distinctEnds.Length == 1 ? distinctEnds[0] : null;
                    var conflict = ScheduleRules.FindConflict(existingSchedule, room.MaPhong, first.Start.Value, expectedEnd, null, today);
                    if (conflict is not null)
                        errors.Add(new(rowNums[0], "roomNumber", FormatConflict(room.TenPhong, conflict)));
                }
            }

            groups.Add(new ExcelStayGroupPreview(
                first.RoomNumber,
                room?.MaPhong,
                first.Start,
                distinctEnds.Length == 1 ? distinctEnds[0] : null,
                rowNums,
                items.Select(x => new StayGuestInput(
                    x.Raw.GuestName, x.GuestTypeId, x.Raw.Document, x.Raw.Phone, x.Raw.Address)).ToArray()));
        }

        return new ExcelImportPreview(errors.Count == 0, [.. groups], [.. errors.OrderBy(e => e.Row)]);
    }

    public async Task CancelStay(string actor, int id, string reason)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        // Same lock order as checkout. A concurrent usage or payment must finish first.
        var stay = await db.Set<PhieuThue>()
            .FromSqlInterpolated($"SELECT * FROM PHIEUTHUE WITH (UPDLOCK, HOLDLOCK) WHERE MaPhieuThue = {id}")
            .SingleOrDefaultAsync();
        if (stay is null || stay.TinhTrang != ActiveStay ||
            await db.Set<ChiTietHoaDon>().AnyAsync(x => x.MaPhieuThue == id))
            throw new ConflictError("Phiếu không còn hoạt động hoặc đã thanh toán.");
        if (await db.Set<SuDungDichVu>().AnyAsync(x => x.MaPhieuThue == id))
            throw new ConflictError("Không thể hủy phiếu đã ghi dịch vụ.");

        var room = await LockRoom(stay.MaPhong);
        if (room is null || room.TinhTrang != ActiveStay)
            throw new ConflictError("Tình trạng phòng đã thay đổi.");
        var details = await db.Set<ChiTietPhieuThue>().Where(x => x.MaPhieuThue == id).ToArrayAsync();
        var booking = stay.MaDatPhong is int key ? await db.Set<PhieuDatPhong>().FindAsync(key) : null;
        if (stay.MaDatPhong.HasValue && (booking?.TrangThai != ReceivedReservation || booking.MaPhong != room.MaPhong))
            throw new ConflictError("Phiếu đặt không còn khớp với phiếu thuê.");

        db.Add(new NhatKy
        {
            TenDangNhap = actor, ThoiGian = DateTime.UtcNow, ThaoTac = "Hủy phiếu thuê",
            DoiTuong = $"PT{id} · {reason}",
            BanSaoPhieuThue = System.Text.Json.JsonSerializer.Serialize(new
            {
                stay, details, room.TinhTrang, TrangThaiDat = booking?.TrangThai
            })
        });
        await db.SaveChangesAsync();
        if (booking != null) booking.TrangThai = PendingReservation;
        room.TinhTrang = "Trống"; // Availability is derived from the restored reservation.
        db.RemoveRange(details);
        db.Remove(stay);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    // Retry only a confirmed deadlock victim. Never replay a timeout or a failed response after commit.
    private async Task<T> InTransaction<T>(string operation, Func<Task<T>> action)
    {
        const int maxAttempts = 3;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await using var tx = await db.Database.BeginTransactionAsync();
                var result = await action();
                await tx.CommitAsync();
                return result;
            }
            catch (Exception ex) when (ex.GetBaseException() is SqlException { Number: 1205 })
            {
                db.ChangeTracker.Clear();
                logger?.LogWarning("SQL deadlock 1205 during {Operation}, attempt {Attempt} of {Limit}",
                    operation, attempt, maxAttempts);
                if (attempt >= maxAttempts)
                    throw new ConflictError("Giao dịch đang tranh chấp. Hãy tải lại và thử lại.");
                await Task.Delay(Random.Shared.Next(30, 90) * attempt);
            }
        }
    }

    private async Task<Phong?> LockRoom(int roomId)
    {
        return await db.Set<Phong>()
            .FromSqlInterpolated($"SELECT * FROM PHONG WITH (UPDLOCK, HOLDLOCK) WHERE MaPhong = {roomId}")
            .SingleOrDefaultAsync();
    }

    private async Task<ScheduleEntry[]> LoadSchedule(IEnumerable<int>? roomIds)
    {
        var ids = roomIds?.Distinct().ToArray();
        var bookingQuery = db.Set<PhieuDatPhong>().AsNoTracking().Where(b => b.TrangThai == PendingReservation);
        var stayQuery = db.Set<PhieuThue>().AsNoTracking().Where(s => s.TinhTrang == ActiveStay);

        if (ids is not null)
        {
            bookingQuery = bookingQuery.Where(b => ids.Contains(b.MaPhong));
            stayQuery = stayQuery.Where(s => ids.Contains(s.MaPhong));
        }

        var bookings = await bookingQuery
            .Select(b => new ScheduleEntry(b.MaDatPhong, b.MaPhong, b.NgayNhanDuKien, b.NgayTraDuKien, false))
            .ToArrayAsync();
        var stays = await stayQuery
            .Select(s => new ScheduleEntry(s.MaPhieuThue, s.MaPhong, s.NgayBatDauThue, s.NgayTraDuKien, true))
            .ToArrayAsync();
        return [.. bookings, .. stays];
    }

    private IQueryable<LoaiPhong> LockedRoomTypes() =>
        db.Set<LoaiPhong>().FromSqlRaw("SELECT * FROM LOAIPHONG WITH (HOLDLOCK)").AsNoTracking();

    // Read after locking the room on every attempt. Shared locks last until commit.
    private async Task<LoaiPhong> ValidateRoomAndCount(Phong room, int count)
    {
        var limit = await MaxGuestsPerRoom();
        if (count < 1 || count > limit)
            throw new ConflictError($"Giới hạn hiện tại là {limit} khách mỗi phòng. Hãy kiểm tra lại danh sách.");
        var type = await LockedRoomTypes().SingleAsync(t => t.MaLoaiPhong == room.MaLoaiPhong);
        if (type.TrangThai != RulesService.RoomTypeActive)
            throw new ValidationError($"Loại phòng '{type.TenLoaiPhong}' đã ngừng áp dụng.");
        return type;
    }

    private async Task<KhachHang> ResolveGuest(string name, int? requestedType, string document, string phone, string? address)
    {
        var existing = await db.Set<KhachHang>()
            .FromSqlInterpolated($"SELECT * FROM CT_KHACHHANG WITH (UPDLOCK, HOLDLOCK) WHERE CCCD = {document}")
            .SingleOrDefaultAsync();
        var guestTypeId = requestedType ?? existing?.MaLoaiKhach ?? 1;
        var guestType = await db.Set<LoaiKhach>()
            .FromSqlRaw("SELECT * FROM LOAIKHACH WITH (HOLDLOCK)").AsNoTracking()
            .SingleOrDefaultAsync(t => t.MaLoaiKhach == guestTypeId)
            ?? throw new ValidationError("Loại khách không tồn tại.", [new(1, "guestTypeId", "Loại khách không hợp lệ.")]);
        if (guestType.TrangThai != ActiveGuestType)
            throw new ValidationError($"Loại khách '{guestType.TenLoaiKhach}' đã ngừng nhận.");

        if (existing is not null)
        {
            if (existing.MaLoaiKhach != guestTypeId || existing.SoDienThoai != phone ||
                !string.Equals(existing.HoTen, name, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrWhiteSpace(address) && !string.IsNullOrWhiteSpace(existing.DiaChi) &&
                 !string.Equals(existing.DiaChi, address, StringComparison.OrdinalIgnoreCase)))
                throw new ConflictError("Thông tin không khớp với hồ sơ đã có. Hãy tra cứu khách hoặc sửa ở mục Hồ sơ khách.");
            if (string.IsNullOrWhiteSpace(existing.DiaChi) && !string.IsNullOrWhiteSpace(address))
                existing.DiaChi = address;
            return existing;
        }

        var created = new KhachHang
        {
            HoTen = name,
            MaLoaiKhach = guestTypeId,
            CCCD = document,
            SoDienThoai = phone,
            DiaChi = address
        };
        db.Set<KhachHang>().Add(created);
        await db.SaveChangesAsync();
        return created;
    }

    private async Task<ReservationDto> LoadReservationDto(int id)
    {
        var x = await (
            from b in db.Set<PhieuDatPhong>().AsNoTracking()
            join p in db.Set<Phong>().AsNoTracking() on b.MaPhong equals p.MaPhong
            join lp in db.Set<LoaiPhong>().AsNoTracking() on p.MaLoaiPhong equals lp.MaLoaiPhong
            join k in db.Set<KhachHang>().AsNoTracking() on b.MaKhachHang equals k.MaKhachHang
            join lk in db.Set<LoaiKhach>().AsNoTracking() on k.MaLoaiKhach equals lk.MaLoaiKhach
            where b.MaDatPhong == id
            select new { b, p, lp, k, lk }
        ).SingleAsync();

        return new ReservationDto(
            x.b.MaDatPhong, x.b.MaPhong, x.p.TenPhong, x.lp.TenLoaiPhong,
            x.k.MaKhachHang, $"KH{x.k.MaKhachHang}",
            new GuestDto(x.k.MaKhachHang, $"KH{x.k.MaKhachHang}", x.k.HoTen, x.k.MaLoaiKhach,
                x.lk.TenLoaiKhach, x.k.CCCD, x.k.SoDienThoai, x.k.DiaChi, null, null),
            x.b.SoKhachDuKien, x.b.NgayNhanDuKien, x.b.NgayTraDuKien,
            DateOnly.FromDateTime(RoomService.VietnamTime(x.b.NgayLap)), x.b.TienDatCoc, x.b.GhiChu, x.b.TrangThai);
    }

    private static string FormatConflict(string roomNumber, ScheduleEntry conflict) =>
        conflict.CheckedIn
            ? $"Trùng lịch phòng {roomNumber} đang thuê từ {conflict.Start:dd/MM/yyyy}" +
              (conflict.End.HasValue ? $" đến {conflict.End:dd/MM/yyyy}." : " (chưa trả).")
            : $"Trùng lịch phòng {roomNumber} đã đặt từ {conflict.Start:dd/MM/yyyy} đến {conflict.End:dd/MM/yyyy}.";

    private static DateOnly? ParseDate(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var s = text.Trim();
        string[] formats = ["yyyy-MM-dd", "dd/MM/yyyy", "d/M/yyyy", "yyyy/MM/dd"];
        if (DateOnly.TryParseExact(s, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var exact))
            return exact;
        if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            return DateOnly.FromDateTime(dt);
        return null;
    }
}

