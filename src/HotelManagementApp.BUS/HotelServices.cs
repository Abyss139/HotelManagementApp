namespace HotelManagementApp.BUS;

public sealed class RoomService(IRoomStore store)
{
    public Task FinishCleaning(string actor, int id, DateTimeOffset? startedAt) =>
        store.FinishCleaning(actor, id, startedAt);

    public Task<RoomTypeDto[]> RoomTypes() => store.RoomTypes();

    public Task<RoomItem[]> Query(RoomQuery query, DateOnly? today = null)
    {
        var now = today ?? TodayVietnam();
        if (query.MinPrice < 0 || query.MaxPrice < 0)
            throw new ValidationError("Giá lọc phải lớn hơn hoặc bằng 0.");
        if (query.MinPrice.HasValue && query.MaxPrice.HasValue && query.MaxPrice < query.MinPrice)
            throw new ValidationError("Giá đến phải lớn hơn hoặc bằng giá từ.");
        if (query.Start.HasValue != query.End.HasValue)
            throw new ValidationError("Cần nhập đủ cả ngày nhận và ngày trả.");
        if (query.Start.HasValue && query.End.HasValue)
        {
            if (query.Start.Value < now)
                throw new ValidationError("Ngày nhận phải từ hôm nay trở đi.");
            if (query.End.Value <= query.Start.Value)
                throw new ValidationError("Ngày trả phải sau ngày nhận.");
        }
        return store.QueryRooms(query, now);
    }

    public Task<RoomItem[]> CreateBatch(string actor, RoomBatchItem[] items, DateOnly? today = null)
    {
        if (items is null || items.Length == 0)
            throw new ValidationError("Cần nhập ít nhất một phòng để lưu danh mục.");

        var errors = new List<RowError>();
        var seen = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var normalized = new RoomBatchItem[items.Length];

        for (var i = 0; i < items.Length; i++)
        {
            var row = i + 1;
            var number = ScheduleRules.Normalize(items[i].Number);
            var note = string.IsNullOrWhiteSpace(items[i].Note) ? null : ScheduleRules.Normalize(items[i].Note);

            if (number.Length is 0 or > 20)
                errors.Add(new(row, "number", "Số phòng cần từ 1 đến 20 ký tự."));
            else if (seen.TryGetValue(number, out var firstRow))
                errors.Add(new(row, "number", $"Số phòng '{number}' bị trùng với dòng {firstRow}."));
            else
                seen[number] = row;

            if (items[i].RoomTypeId <= 0)
                errors.Add(new(row, "roomTypeId", "Hãy chọn loại phòng."));

            if (note is not null && note.Length > 255)
                errors.Add(new(row, "note", "Ghi chú tối đa 255 ký tự."));

            normalized[i] = new(number, items[i].RoomTypeId, note);
        }

        if (errors.Count > 0)
            throw new ValidationError("Danh mục phòng có dữ liệu chưa hợp lệ. Không có dòng nào được lưu.", [.. errors]);

        return store.CreateBatch(actor, normalized, today ?? TodayVietnam());
    }

    // SQL datetime does not preserve DateTimeKind. Reservation timestamps are stored in UTC.
    public static DateTime VietnamTime(DateTime utc) => DateTime.SpecifyKind(utc.AddHours(7), DateTimeKind.Unspecified);
    public static DateTime VietnamNow() => VietnamTime(DateTime.UtcNow);
    public static DateOnly TodayVietnam() => DateOnly.FromDateTime(VietnamNow());
}

public sealed class GuestService(IGuestStore store)
{
    public Task<GuestTypeDto[]> GuestTypes() => store.GuestTypes();

    public Task<PagedResult<GuestDto>> Search(string? q, int page = 1, int pageSize = 20)
    {
        var p = Math.Max(1, page);
        var size = Math.Clamp(pageSize, 1, 50);
        return store.SearchGuests(string.IsNullOrWhiteSpace(q) ? null : q.Trim(), p, size);
    }

    public Task<GuestDto> Create(string actor, GuestInput input) =>
        store.CreateGuest(actor, Validate(input));

    public Task<GuestDto> Update(string actor, int id, GuestInput input)
    {
        if (id <= 0) throw new ValidationError("Mã khách hàng không hợp lệ.");
        return store.UpdateGuest(actor, id, Validate(input));
    }

    public Task<PagedResult<StayHistoryItem>> History(string? q, int? guestId, DateOnly? from, DateOnly? to, int page = 1, int pageSize = 20)
    {
        if (from.HasValue && to.HasValue && to.Value < from.Value)
            throw new ValidationError("Đến ngày phải lớn hơn hoặc bằng từ ngày.");
        var p = Math.Max(1, page);
        var size = Math.Clamp(pageSize, 1, 50);
        return store.SearchHistory(string.IsNullOrWhiteSpace(q) ? null : q.Trim(), guestId, from, to, p, size);
    }

    public static GuestInput Validate(GuestInput input)
    {
        var errors = new List<RowError>();
        var name = ScheduleRules.Normalize(input.Name);
        var doc = input.Document?.Trim() ?? "";
        var phone = input.Phone?.Trim() ?? "";
        var address = string.IsNullOrWhiteSpace(input.Address) ? null : ScheduleRules.Normalize(input.Address);

        if (name.Length is 0 or > 100)
            errors.Add(new(1, "name", "Họ tên khách cần từ 1 đến 100 ký tự."));
        if (input.GuestTypeId <= 0)
            errors.Add(new(1, "guestTypeId", "Hãy chọn loại khách."));
        if (!ScheduleRules.IsValidDocument(doc))
            errors.Add(new(1, "document", ScheduleRules.DocumentHint));
        if (!ScheduleRules.IsValidPhone(phone))
            errors.Add(new(1, "phone", ScheduleRules.PhoneHint));
        if (address is not null && address.Length > 255)
            errors.Add(new(1, "address", "Địa chỉ tối đa 255 ký tự."));

        if (errors.Count > 0)
            throw new ValidationError(errors[0].Message, [.. errors]);

        return new(name, input.GuestTypeId, doc, phone, address, input.Version);
    }
}

public sealed class FrontDeskService(IFrontDeskStore store)
{
    public Task CancelStay(string actor, int id, string reason)
    {
        reason = reason.Trim();
        if (id <= 0 || reason.Length is < 1 or > 80 || reason.Any(char.IsControl))
            throw new ValidationError("Cần mã phiếu hợp lệ và lý do hủy từ 1 đến 80 ký tự trên một dòng.");
        return store.CancelStay(actor, id, reason);
    }

    public Task<int> MaxGuestsPerRoom() => store.MaxGuestsPerRoom();
    public Task<ReservationDto[]> ListReservations() => store.ListReservations();
    public Task<StayDto[]> ListStays() => store.ListStays();

    public async Task<ReservationDto> CreateReservation(string actor, ReservationInput input, DateOnly? today = null)
    {
        var now = today ?? RoomService.TodayVietnam();
        var cleaned = await ValidateReservation(input, now);
        return await store.CreateReservation(actor, cleaned, now);
    }

    public async Task<ReservationDto> UpdateReservation(string actor, int id, ReservationInput input, DateOnly? today = null)
    {
        if (id <= 0) throw new ValidationError("Mã phiếu đặt không hợp lệ.");
        var now = today ?? RoomService.TodayVietnam();
        var cleaned = await ValidateReservation(input, now);
        return await store.UpdateReservation(actor, id, cleaned, now);
    }

    public async Task<StayDto> CheckIn(string actor, StayInput input, DateOnly? today = null)
    {
        var now = today ?? RoomService.TodayVietnam();
        var cleaned = await ValidateStay(input, now);
        return await store.CheckIn(actor, cleaned, now);
    }

    public Task<ExcelImportPreview> PreviewExcel(ExcelStayRow[] rows, DateOnly? today = null)
    {
        if (rows is null || rows.Length == 0)
            throw new ValidationError("Tệp Excel không có dòng dữ liệu nào.");
        return store.PreviewExcel(rows, today ?? RoomService.TodayVietnam());
    }

    public Task<StayDto[]> CommitExcel(string actor, ExcelStayRow[] rows, DateOnly? today = null)
    {
        if (rows is null || rows.Length == 0)
            throw new ValidationError("Tệp Excel không có dòng dữ liệu nào.");
        return store.CommitExcel(actor, rows, today ?? RoomService.TodayVietnam());
    }

    private async Task<ReservationInput> ValidateReservation(ReservationInput input, DateOnly today)
    {
        var maxGuests = await store.MaxGuestsPerRoom();
        var errors = new List<RowError>();

        if (input.RoomId <= 0)
            errors.Add(new(1, "roomId", "Hãy chọn phòng đặt."));
        if (input.Start < today)
            errors.Add(new(1, "start", "Ngày nhận phòng phải từ hôm nay trở đi."));
        if (input.End <= input.Start)
            errors.Add(new(1, "end", "Ngày trả dự kiến phải sau ngày nhận."));
        if (input.Count < 1 || input.Count > maxGuests)
            errors.Add(new(1, "count", $"Số khách phải từ 1 đến {maxGuests}."));
        if (input.Deposit < 0 || input.Deposit > 999999999999999999m || input.Deposit != decimal.Truncate(input.Deposit))
            errors.Add(new(1, "deposit", "Tiền cọc phải là số nguyên không âm, tối đa 18 chữ số."));

        var guest = input.Guest ?? new("", "", "");
        var name = ScheduleRules.Normalize(guest.Name);
        var doc = guest.Document?.Trim() ?? "";
        var phone = guest.Phone?.Trim() ?? "";
        var address = string.IsNullOrWhiteSpace(guest.Address) ? null : ScheduleRules.Normalize(guest.Address);
        var note = string.IsNullOrWhiteSpace(input.Note) ? null : ScheduleRules.Normalize(input.Note);

        if (name.Length is 0 or > 100)
            errors.Add(new(1, "name", "Họ tên người đặt cần từ 1 đến 100 ký tự."));
        if (!ScheduleRules.IsValidDocument(doc))
            errors.Add(new(1, "document", ScheduleRules.DocumentHint));
        if (!ScheduleRules.IsValidPhone(phone))
            errors.Add(new(1, "phone", ScheduleRules.PhoneHint));
        if (address?.Length > 255)
            errors.Add(new(1, "address", "Địa chỉ tối đa 255 ký tự."));
        if (note is not null && note.Length > 255)
            errors.Add(new(1, "note", "Ghi chú tối đa 255 ký tự."));

        if (errors.Count > 0)
            throw new ValidationError(errors[0].Message, [.. errors]);

        return new(input.RoomId, input.Start, input.End, input.Count, input.Deposit, note,
            new(name, doc, phone, guest.GuestTypeId, address));
    }

    private async Task<StayInput> ValidateStay(StayInput input, DateOnly today)
    {
        var maxGuests = await store.MaxGuestsPerRoom();
        var errors = new List<RowError>();

        if (input.RoomId <= 0)
            errors.Add(new(1, "roomId", "Hãy chọn phòng nhận."));
        if (input.Start > today)
            errors.Add(new(1, "start", "Chưa đến ngày nhận phòng."));
        if (input.End.HasValue && input.End.Value <= input.Start)
            errors.Add(new(1, "end", "Ngày trả dự kiến phải sau ngày bắt đầu thuê."));
        if (input.End.HasValue && input.End.Value <= today)
            errors.Add(new(1, "end", "Ngày trả dự kiến phải sau hôm nay."));
        if (input.Guests is null || input.Guests.Length == 0)
            errors.Add(new(1, "guests", "Cần ít nhất một khách lưu trú."));
        else if (input.Guests.Length > maxGuests)
            errors.Add(new(1, "guests", $"Số khách vượt giới hạn {maxGuests} người mỗi phòng."));

        var cleanedGuests = new List<StayGuestInput>();
        if (input.Guests is not null)
        {
            var seenDocs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < input.Guests.Length; i++)
            {
                var row = i + 1;
                var g = input.Guests[i];
                var name = ScheduleRules.Normalize(g.Name);
                var doc = g.Document?.Trim() ?? "";
                var phone = g.Phone?.Trim() ?? "";
                var address = ScheduleRules.Normalize(g.Address);

                if (name.Length is 0 or > 100)
                    errors.Add(new(row, "name", $"Khách {row}: Nhập họ tên (1–100 ký tự)."));
                if (g.GuestTypeId <= 0)
                    errors.Add(new(row, "guestTypeId", $"Khách {row}: Chọn loại khách."));
                if (!ScheduleRules.IsValidDocument(doc))
                    errors.Add(new(row, "document", $"Khách {row}: {ScheduleRules.DocumentHint}"));
                else if (!seenDocs.Add(doc))
                    errors.Add(new(row, "document", $"Khách {row}: Giấy tờ '{doc}' bị trùng trong cùng phiếu."));
                if (!ScheduleRules.IsValidPhone(phone))
                    errors.Add(new(row, "phone", $"Khách {row}: {ScheduleRules.PhoneHint}"));
                if (address.Length is 0 or > 255)
                    errors.Add(new(row, "address", $"Khách {row}: Nhập địa chỉ (1–255 ký tự)."));

                cleanedGuests.Add(new(name, g.GuestTypeId, doc, phone, address));
            }
        }

        if (errors.Count > 0)
            throw new ValidationError(errors[0].Message, [.. errors]);

        return new(input.RoomId, input.Start, input.End, input.ReservationId, [.. cleanedGuests]);
    }
}

