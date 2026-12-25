namespace HotelManagementApp.BUS;

public record SurchargeDto(int GuestOrder, decimal Rate, decimal RatePercent, DateOnly EffectiveDate, bool IsEffective)
{
    public bool IsCurrent { get; init; }
}

public record RulesSnapshotDto(
    RoomTypeDto[] RoomTypes,
    GuestTypeDto[] GuestTypes,
    int MaxGuestsPerRoom,
    SurchargeDto[] Surcharges);

public record RoomTypeInput(
    string Name,
    decimal Price,
    string? Status = null,
    decimal? NextPrice = null,
    DateOnly? NextDate = null);

public record GuestTypeInput(
    string Name,
    decimal Coefficient,
    string? Status = null);

public record MaxGuestsInput(int MaxGuests);

public record SurchargeBatchItem(int GuestOrder, decimal RatePercent, DateOnly EffectiveDate);

public record RevenueReportInput(int Month, int Year);

public record RevenueReportLineDto(
    int RoomTypeId,
    string RoomTypeName,
    decimal Revenue,
    decimal Percentage);

public record RevenueReportDto(
    int Id,
    int Month,
    int Year,
    decimal TotalRevenue,
    RevenueReportLineDto[] Lines);

public record RevenueReportSummaryDto(
    int Id,
    int Month,
    int Year,
    decimal TotalRevenue);

public static class RevenueCalculator
{
    /// <summary>
    /// Tính tổng doanh thu tiền phòng và tỷ lệ (%) theo từng loại phòng cho BM5.
    /// Xử lý tháng doanh thu bằng 0 (tổng 0, tất cả tỷ lệ 0%).
    /// </summary>
    public static (decimal Total, RevenueReportLineDto[] Lines) Compute(
        IReadOnlyList<(int RoomTypeId, string RoomTypeName)> roomTypes,
        IReadOnlyDictionary<int, decimal> revenueByType)
    {
        var total = roomTypes.Sum(t => revenueByType.GetValueOrDefault(t.RoomTypeId, 0m));
        var lines = roomTypes.Select(t =>
        {
            var rev = revenueByType.GetValueOrDefault(t.RoomTypeId, 0m);
            var pct = total == 0m
                ? 0m
                : Math.Round(rev / total * 100m, 2, MidpointRounding.AwayFromZero);
            return new RevenueReportLineDto(t.RoomTypeId, t.RoomTypeName, rev, pct);
        }).ToArray();

        return (total, lines);
    }
}

public interface IRulesStore
{
    Task<RulesSnapshotDto> GetRules(DateOnly today);
    Task<RoomTypeDto> CreateRoomType(string actor, RoomTypeInput input, DateOnly today);
    Task<RoomTypeDto> UpdateRoomType(string actor, int id, RoomTypeInput input, DateOnly today);
    Task<GuestTypeDto> CreateGuestType(string actor, GuestTypeInput input);
    Task<GuestTypeDto> UpdateGuestType(string actor, int id, GuestTypeInput input);
    Task<int> UpdateMaxGuests(string actor, int maxGuests);
    Task<SurchargeDto[]> SaveSurchargesBatch(string actor, SurchargeBatchItem[] items, DateOnly today);
}

public record ServiceRevenue(int ServiceId, string Name, string Unit, long Quantity, decimal Amount);

public interface IReportStore
{
    Task<ServiceRevenue[]> ServiceTotals(int month, int year);
    Task<RevenueReportDto> Generate(string actor, int month, int year);
    Task<RevenueReportSummaryDto[]> List();
    Task<RevenueReportDto?> Get(int id);
}

public sealed class RulesService(IRulesStore store)
{
    public const string RoomTypeActive = "Đang áp dụng";
    public const string RoomTypeInactive = "Ngừng áp dụng";
    public const string GuestTypeActive = "Đang nhận";
    public const string GuestTypeInactive = "Ngừng nhận";

    public Task<RulesSnapshotDto> GetRules(DateOnly? today = null) =>
        store.GetRules(today ?? RoomService.TodayVietnam());

    public Task<RoomTypeDto> CreateRoomType(string actor, RoomTypeInput input, DateOnly? today = null)
    {
        var now = today ?? RoomService.TodayVietnam();
        return store.CreateRoomType(actor, ValidateRoomType(input, RoomTypeActive, now), now);
    }

    public Task<RoomTypeDto> UpdateRoomType(string actor, int id, RoomTypeInput input, DateOnly? today = null)
    {
        if (id <= 0) throw new ValidationError("Mã loại phòng không hợp lệ.");
        var now = today ?? RoomService.TodayVietnam();
        var status = string.IsNullOrWhiteSpace(input.Status) ? RoomTypeActive : input.Status.Trim();
        if (status != RoomTypeActive && status != RoomTypeInactive)
            throw new ValidationError("Trạng thái loại phòng không hợp lệ.");
        return store.UpdateRoomType(actor, id, ValidateRoomType(input, status, now), now);
    }

    public Task<GuestTypeDto> CreateGuestType(string actor, GuestTypeInput input) =>
        store.CreateGuestType(actor, ValidateGuestType(input, GuestTypeActive));

    public Task<GuestTypeDto> UpdateGuestType(string actor, int id, GuestTypeInput input)
    {
        if (id <= 0) throw new ValidationError("Mã loại khách không hợp lệ.");
        var status = string.IsNullOrWhiteSpace(input.Status) ? GuestTypeActive : input.Status.Trim();
        if (status != GuestTypeActive && status != GuestTypeInactive)
            throw new ValidationError("Trạng thái loại khách không hợp lệ.");
        return store.UpdateGuestType(actor, id, ValidateGuestType(input, status));
    }

    public Task<int> UpdateMaxGuests(string actor, int maxGuests)
    {
        if (maxGuests < 1 || maxGuests > 20)
            throw new ValidationError("Số khách tối đa phải là số nguyên từ 1 đến 20.");
        return store.UpdateMaxGuests(actor, maxGuests);
    }

    public async Task<SurchargeDto[]> SaveSurchargesBatch(string actor, SurchargeBatchItem[] items, DateOnly? today = null)
    {
        if (items is null || items.Length == 0)
            throw new ValidationError("Cần nhập ít nhất một dòng phụ thu.");

        var now = today ?? RoomService.TodayVietnam();
        var snapshot = await store.GetRules(now);
        var maxGuests = snapshot.MaxGuestsPerRoom;
        var errors = new List<RowError>();
        var seen = new Dictionary<(int Order, DateOnly Date), int>();

        for (var i = 0; i < items.Length; i++)
        {
            var row = i + 1;
            var item = items[i];
            if (item.GuestOrder < 2 || item.GuestOrder > maxGuests)
                errors.Add(new(row, "guestOrder", $"Thứ tự khách phải từ 2 đến {maxGuests}."));
            if (item.RatePercent < 0 || item.RatePercent > 100 || item.RatePercent != decimal.Truncate(item.RatePercent))
                errors.Add(new(row, "ratePercent", "Tỷ lệ phụ thu phải là số nguyên từ 0% đến 100%."));
            if (item.EffectiveDate < now)
                errors.Add(new(row, "effectiveDate", "Ngày áp dụng phải từ hôm nay trở đi."));

            var key = (item.GuestOrder, item.EffectiveDate);
            if (seen.TryGetValue(key, out var firstRow))
                errors.Add(new(row, "guestOrder", $"Trùng thứ tự khách {item.GuestOrder} và ngày {item.EffectiveDate:dd/MM/yyyy} với dòng {firstRow}."));
            else
                seen[key] = row;
        }

        if (errors.Count > 0)
            throw new ValidationError("Danh sách phụ thu có dòng không hợp lệ. Toàn bộ lô đã được hoàn tác.", [.. errors]);

        return await store.SaveSurchargesBatch(actor, items, now);
    }

    private static RoomTypeInput ValidateRoomType(RoomTypeInput input, string status, DateOnly today)
    {
        var name = ScheduleRules.Normalize(input.Name);
        if (name.Length is 0 or > 50)
            throw new ValidationError("Tên loại phòng cần từ 1 đến 50 ký tự.");
        if (input.Price <= 0 || input.Price != decimal.Truncate(input.Price))
            throw new ValidationError("Đơn giá phòng phải là số nguyên dương.");
        if (input.NextPrice.HasValue != input.NextDate.HasValue)
            throw new ValidationError("Khi hẹn đổi giá, cần nhập đủ cả đơn giá mới và ngày áp dụng.");
        if (input.NextPrice.HasValue && input.NextDate.HasValue)
        {
            if (input.NextPrice.Value <= 0 || input.NextPrice.Value != decimal.Truncate(input.NextPrice.Value))
                throw new ValidationError("Đơn giá kế tiếp phải là số nguyên dương.");
            if (input.NextDate.Value < today)
                throw new ValidationError("Ngày đổi giá kế tiếp phải từ hôm nay trở đi.");
        }
        return new(name, input.Price, status, input.NextPrice, input.NextDate);
    }

    private static GuestTypeInput ValidateGuestType(GuestTypeInput input, string status)
    {
        var name = ScheduleRules.Normalize(input.Name);
        if (name.Length is 0 or > 50)
            throw new ValidationError("Tên loại khách cần từ 1 đến 50 ký tự.");
        if (input.Coefficient <= 0 || input.Coefficient > 10)
            throw new ValidationError("Hệ số khách phải lớn hơn 0 và tối đa 10.");
        return new(name, Math.Round(input.Coefficient, 2, MidpointRounding.AwayFromZero), status);
    }
}

public sealed class ReportService(IReportStore store)
{
    public Task<ServiceRevenue[]> ServiceTotals(int month, int year)
    {
        if (month is < 1 or > 12 || year is < 2000 or > 2100)
            throw new ValidationError("Kỳ báo cáo không hợp lệ.");
        return store.ServiceTotals(month, year);
    }

    public Task<RevenueReportDto> Generate(string actor, RevenueReportInput input)
    {
        if (input.Month is < 1 or > 12)
            throw new ValidationError("Tháng báo cáo phải từ 1 đến 12.");
        if (input.Year is < 2000 or > 2100)
            throw new ValidationError("Năm báo cáo không hợp lệ.");
        return store.Generate(actor, input.Month, input.Year);
    }

    public Task<RevenueReportSummaryDto[]> List() => store.List();
    public Task<RevenueReportDto?> Get(int id) => store.Get(id);
}

