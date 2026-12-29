namespace HotelManagementApp.BUS;

public record RoomTypeDto(
    int Id,
    string Name,
    decimal Price,
    string Status,
    DateOnly EffectiveDate,
    decimal? NextPrice,
    DateOnly? NextDate);

public record RoomItem(
    int Id,
    string Number,
    string Type,
    int TypeId,
    decimal Price,
    string Status,
    string Now,
    string? Note,
    DateTimeOffset? CleaningStartedAt = null,
    bool CleaningOverdue = false);

public record RoomBatchItem(string Number, int RoomTypeId, string? Note);

public record RoomQuery(
    string? Number = null,
    string? Type = null,
    string? Status = null,
    decimal? MinPrice = null,
    decimal? MaxPrice = null,
    DateOnly? Start = null,
    DateOnly? End = null);

public record GuestTypeDto(int Id, string Name, decimal Coefficient, string Status);

public record GuestDto(
    int Id,
    string Code,
    string Name,
    int GuestTypeId,
    string GuestTypeName,
    string Document,
    string Phone,
    string? Address,
    string? CurrentRoom,
    DateOnly? LastStayDate)
{
    // Compare the editable snapshot, independent of the current stay and room.
    public string Version => Fingerprint(Name, GuestTypeId, Document, Phone, Address);

    public static string Fingerprint(string name, int type, string document, string phone, string? address) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new { name, type, document, phone, address })));
}

public record GuestInput(
    string Name,
    int GuestTypeId,
    string Document,
    string Phone,
    string? Address,
    string? Version = null);

public record PagedResult<T>(T[] Items, int Total, int Page, int PageSize);

public record StayHistoryItem(
    int StayId,
    string StayCode,
    int CustomerId,
    string CustomerCode,
    string CustomerName,
    string Document,
    string Phone,
    string RoomNumber,
    string RoomType,
    DateOnly StartDate,
    DateOnly? ExpectedEndDate,
    DateOnly? CheckoutDate,
    string StayStatus,
    int? InvoiceId,
    decimal? InvoiceTotal,
    decimal? RoomTotal,
    string InvoiceStatus,
    decimal? StayTotal = null);

public record ReservationGuestInput(
    string Name,
    string Document,
    string Phone,
    int? GuestTypeId = null,
    string? Address = null);

public record ReservationInput(
    int RoomId,
    DateOnly Start,
    DateOnly End,
    int Count,
    decimal Deposit,
    string? Note,
    ReservationGuestInput Guest);

public record ReservationDto(
    int Id,
    int RoomId,
    string Number,
    string RoomType,
    int CustomerId,
    string CustomerCode,
    GuestDto Guest,
    int Count,
    DateOnly Start,
    DateOnly End,
    DateOnly Created,
    decimal Deposit,
    string? Note,
    string Status);

public record StayGuestInput(
    string Name,
    int GuestTypeId,
    string Document,
    string Phone,
    string Address);

public record StayInput(
    int RoomId,
    DateOnly Start,
    DateOnly? End,
    int? ReservationId,
    StayGuestInput[] Guests);

public record StayGuestDto(
    int Id,
    string Code,
    string Name,
    int GuestTypeId,
    string Type,
    string Document,
    string Phone,
    string Address);

public record StayDto(
    int Id,
    string Code,
    int RoomId,
    string Number,
    string RoomType,
    DateOnly Start,
    DateOnly? End,
    decimal Price,
    string Status,
    int? ReservationId,
    decimal Deposit,
    StayGuestDto[] Guests);

public record ExcelStayRow(
    int RowNumber,
    string RoomNumber,
    string StartDate,
    string? ExpectedEndDate,
    string GuestName,
    string GuestTypeName,
    string Document,
    string Phone,
    string Address);

public record ExcelStayGroupPreview(
    string RoomNumber,
    int? RoomId,
    DateOnly? StartDate,
    DateOnly? ExpectedEndDate,
    int[] RowNumbers,
    StayGuestInput[] Guests);

public record ExcelImportPreview(
    bool Valid,
    ExcelStayGroupPreview[] Groups,
    RowError[] Errors);

public interface IRoomStore
{
    Task<RoomTypeDto[]> RoomTypes();
    Task FinishCleaning(string actor, int id, DateTimeOffset? startedAt);
    Task<RoomItem[]> QueryRooms(RoomQuery query, DateOnly today);
    Task<RoomItem[]> CreateBatch(string actor, RoomBatchItem[] items, DateOnly today);
}

public interface IGuestStore
{
    Task<GuestTypeDto[]> GuestTypes();
    Task<PagedResult<GuestDto>> SearchGuests(string? q, int page, int pageSize);
    Task<GuestDto> CreateGuest(string actor, GuestInput input);
    Task<GuestDto> UpdateGuest(string actor, int id, GuestInput input);
    Task<PagedResult<StayHistoryItem>> SearchHistory(string? q, int? guestId, DateOnly? from, DateOnly? to, int page, int pageSize);
}

public interface IFrontDeskStore
{
    Task CancelStay(string actor, int id, string reason);
    Task<int> MaxGuestsPerRoom();
    Task<ReservationDto[]> ListReservations();
    Task<ReservationDto> CreateReservation(string actor, ReservationInput input, DateOnly today);
    Task<ReservationDto> UpdateReservation(string actor, int id, ReservationInput input, DateOnly today);
    Task<StayDto[]> ListStays();
    Task<StayDto> CheckIn(string actor, StayInput input, DateOnly today);
    Task<ExcelImportPreview> PreviewExcel(ExcelStayRow[] rows, DateOnly today);
    Task<StayDto[]> CommitExcel(string actor, ExcelStayRow[] rows, DateOnly today);
}

