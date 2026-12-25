namespace HotelManagementApp.BUS;

public record ServiceDto(int Id, string Code, string Name, string Unit, decimal Price, string Status);

public record ServiceInput(string Name, string Unit, decimal Price, string? Status = null);

public record ServiceUsageDto(
    int Id,
    int StayId,
    int ServiceId,
    string ServiceName,
    string Unit,
    DateTime UsedAt,
    int Quantity,
    decimal UnitPrice,
    decimal Amount);

public record ServiceUsageInput(int ServiceId, int Quantity);

public record InvoicePreviewInput(int[] StayIds, DateOnly? PaymentDate = null);

public record InvoiceCreateInput(
    int[] StayIds,
    string PayerName,
    string? PayerAddress,
    DateOnly? PaymentDate = null,
    decimal? ExpectedTotal = null,
    bool IsOrganization = false);

public record InvoiceSummaryDto(
    int Id,
    string Code,
    DateTime PaymentDate,
    string PayerName,
    string? PayerAddress,
    decimal RoomTotal,
    decimal ServiceTotal,
    decimal DepositTotal,
    decimal Total,
    string CreatedBy,
    int RoomCount,
    string[] RoomNumbers);

public record InvoiceDetailDto(
    int Id,
    string Code,
    DateTime PaymentDate,
    string PayerName,
    string? PayerAddress,
    decimal RoomTotal,
    decimal ServiceTotal,
    decimal DepositTotal,
    decimal Total,
    string CreatedBy,
    StayChargeLine[] Lines,
    ServiceUsageDto[] Services);

public interface IServiceStore
{
    Task<ServiceDto[]> ListServices(bool activeOnly);
    Task<ServiceDto> CreateService(string actor, ServiceInput input);
    Task<ServiceDto> UpdateService(string actor, int id, ServiceInput input);
    Task<ServiceUsageDto[]> ListStayServices(int stayId);
    Task<ServiceUsageDto> RecordUsage(string actor, int stayId, ServiceUsageInput input);
    Task ChangeUsage(string actor, int stayId, int id, ServiceUsageInput? input);
}

public interface IInvoiceStore
{
    Task<InvoiceCalculation> Preview(int[] stayIds, DateOnly paymentDate);
    Task<InvoiceDetailDto> CreateInvoice(string actor, InvoiceCreateInput input, DateOnly paymentDate);
    Task<InvoiceSummaryDto[]> ListInvoices();
    Task<InvoiceDetailDto?> GetInvoice(int id);
}

public sealed class ServiceCatalogService(IServiceStore store)
{
    public const string Active = "Đang cung cấp";
    public const string Inactive = "Ngừng cung cấp";

    public Task<ServiceDto[]> List(bool activeOnly = false) => store.ListServices(activeOnly);

    public Task<ServiceDto> Create(string actor, ServiceInput input) =>
        store.CreateService(actor, Validate(input, Active));

    public Task<ServiceDto> Update(string actor, int id, ServiceInput input)
    {
        if (id <= 0) throw new ValidationError("Mã dịch vụ không hợp lệ.");
        var status = string.IsNullOrWhiteSpace(input.Status) ? Active : input.Status.Trim();
        if (status != Active && status != Inactive)
            throw new ValidationError("Trạng thái dịch vụ phải là 'Đang cung cấp' hoặc 'Ngừng cung cấp'.");
        return store.UpdateService(actor, id, Validate(input, status));
    }

    public Task<ServiceUsageDto[]> ListStayServices(int stayId)
    {
        if (stayId <= 0) throw new ValidationError("Mã phiếu thuê không hợp lệ.");
        return store.ListStayServices(stayId);
    }

    public Task ChangeUsage(string actor, int stayId, int id, ServiceUsageInput? input)
    {
        if (input is { Quantity: <= 0 } or { ServiceId: <= 0 })
            throw new ValidationError("Chọn dịch vụ và nhập số lượng nguyên dương.");
        return store.ChangeUsage(actor, stayId, id, input);
    }

    public Task<ServiceUsageDto> RecordUsage(string actor, int stayId, ServiceUsageInput input)
    {
        if (stayId <= 0) throw new ValidationError("Mã phiếu thuê không hợp lệ.");
        if (input.ServiceId <= 0) throw new ValidationError("Hãy chọn dịch vụ.");
        if (input.Quantity <= 0) throw new ValidationError("Số lượng dịch vụ phải là số nguyên dương.");
        return store.RecordUsage(actor, stayId, input);
    }

    private static ServiceInput Validate(ServiceInput input, string status)
    {
        var name = ScheduleRules.Normalize(input.Name);
        var unit = ScheduleRules.Normalize(input.Unit);
        if (name.Length is 0 or > 100)
            throw new ValidationError("Tên dịch vụ cần từ 1 đến 100 ký tự.");
        if (unit.Length is 0 or > 20)
            throw new ValidationError("Đơn vị tính cần từ 1 đến 20 ký tự.");
        if (input.Price <= 0 || input.Price != decimal.Truncate(input.Price))
            throw new ValidationError("Đơn giá dịch vụ phải là số nguyên dương.");
        return new(name, unit, input.Price, status);
    }
}

public sealed class InvoiceService(IInvoiceStore store)
{
    public Task<InvoiceCalculation> Preview(InvoicePreviewInput input, DateOnly? today = null)
    {
        var ids = NormalizeStayIds(input.StayIds);
        return store.Preview(ids, PaymentDay(input.PaymentDate, today));
    }

    public Task<InvoiceDetailDto> Create(string actor, InvoiceCreateInput input, DateOnly? today = null)
    {
        var ids = NormalizeStayIds(input.StayIds);
        var payerName = ScheduleRules.Normalize(input.PayerName);
        var payerAddress = string.IsNullOrWhiteSpace(input.PayerAddress)
            ? null
            : ScheduleRules.Normalize(input.PayerAddress);

        if (payerName.Length is 0 or > 150)
            throw new ValidationError("Tên khách hàng hoặc cơ quan cần từ 1 đến 150 ký tự.");
        if (payerAddress is not null && payerAddress.Length > 255)
            throw new ValidationError("Địa chỉ tối đa 255 ký tự.");

        var day = PaymentDay(input.PaymentDate, today);
        var cleaned = input with { StayIds = ids, PayerName = payerName, PayerAddress = payerAddress, PaymentDate = day };
        return store.CreateInvoice(actor, cleaned, day);
    }

    private static DateOnly PaymentDay(DateOnly? requested, DateOnly? today)
    {
        var day = today ?? RoomService.TodayVietnam();
        if (requested.HasValue && requested != day)
            throw new ConflictError("Ngày thanh toán phải là hôm nay theo giờ Việt Nam. Vui lòng xem trước lại.");
        return day;
    }

    public Task<InvoiceSummaryDto[]> List() => store.ListInvoices();

    public Task<InvoiceDetailDto?> Get(int id) => store.GetInvoice(id);

    private static int[] NormalizeStayIds(int[]? stayIds)
    {
        if (stayIds is null || stayIds.Length == 0)
            throw new ValidationError("Cần chọn ít nhất một phiếu thuê để thanh toán.");
        var distinct = stayIds.Distinct().ToArray();
        if (distinct.Any(id => id <= 0))
            throw new ValidationError("Danh sách mã phiếu thuê không hợp lệ.");
        return distinct;
    }
}

