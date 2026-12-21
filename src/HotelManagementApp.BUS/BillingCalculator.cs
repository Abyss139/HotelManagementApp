namespace HotelManagementApp.BUS;

public record SurchargeRule(int GuestOrder, decimal Rate, DateOnly EffectiveDate);

public record StayChargeInput(
    int StayId,
    string StayCode,
    int RoomId,
    string RoomNumber,
    string RoomType,
    DateOnly StartDate,
    decimal BasePrice,
    decimal[] GuestCoefficients,
    decimal ServiceTotal,
    decimal Deposit);

public record StayChargeLine(
    int StayId,
    string StayCode,
    int RoomId,
    string RoomNumber,
    string RoomType,
    DateOnly StartDate,
    int Days,
    int GuestCount,
    decimal BasePrice,
    decimal SurchargeRate,
    decimal MaxGuestCoefficient,
    decimal AppliedUnitPrice,
    decimal RoomAmount,
    decimal ServiceAmount,
    decimal DepositAmount,
    decimal NetAmount)
{
    // Difference after applying the same daily rounding as the invoice.
    public decimal SurchargeAmount => RoomAmount -
        Days * Math.Round(BasePrice * MaxGuestCoefficient, 0, MidpointRounding.AwayFromZero);
}

public record InvoiceCalculation(
    DateOnly PaymentDate,
    StayChargeLine[] Lines,
    decimal TotalRoomAmount,
    decimal TotalServiceAmount,
    decimal TotalDepositAmount,
    decimal NetTotal,
    decimal RefundDue);

public static class BillingCalculator
{
    /// <summary>
    /// Tính tiền phòng, phụ thu theo thứ tự khách, hệ số khách cao nhất, dịch vụ và cọc
    /// theo mục 5 của KeHoachThietKe.md. Dùng chung cho xem trước và chốt hóa đơn BM4.
    /// </summary>
    public static InvoiceCalculation Calculate(
        IReadOnlyList<StayChargeInput> stays,
        IReadOnlyList<SurchargeRule> surcharges,
        DateOnly paymentDate)
    {
        if (stays.Count == 0)
            throw new ValidationError("Cần chọn ít nhất một phiếu thuê để thanh toán.");

        var lines = new List<StayChargeLine>(stays.Count);
        foreach (var stay in stays)
        {
            if (paymentDate < stay.StartDate)
                throw new ValidationError(
                    $"Ngày thanh toán ({paymentDate:dd/MM/yyyy}) không được trước ngày bắt đầu thuê của phòng {stay.RoomNumber} ({stay.StartDate:dd/MM/yyyy}).");

            var days = Math.Max(1, paymentDate.DayNumber - stay.StartDate.DayNumber);
            var guestCount = stay.GuestCoefficients.Length;
            var maxCoeff = guestCount > 0 ? stay.GuestCoefficients.Max() : 1m;

            decimal surchargeRate = 0m;
            for (var order = 2; order <= guestCount; order++)
            {
                var matched = surcharges
                    .Where(s => s.GuestOrder == order && s.EffectiveDate <= paymentDate)
                    .OrderByDescending(s => s.EffectiveDate)
                    .FirstOrDefault();
                if (matched is not null)
                    surchargeRate += matched.Rate;
            }

            var appliedUnitPrice = Math.Round(
                stay.BasePrice * (1m + surchargeRate) * maxCoeff,
                0,
                MidpointRounding.AwayFromZero);
            var roomAmount = days * appliedUnitPrice;
            var netAmount = roomAmount + stay.ServiceTotal - stay.Deposit;

            lines.Add(new StayChargeLine(
                stay.StayId,
                stay.StayCode,
                stay.RoomId,
                stay.RoomNumber,
                stay.RoomType,
                stay.StartDate,
                days,
                guestCount,
                stay.BasePrice,
                surchargeRate,
                maxCoeff,
                appliedUnitPrice,
                roomAmount,
                stay.ServiceTotal,
                stay.Deposit,
                netAmount));
        }

        var totalRoom = lines.Sum(l => l.RoomAmount);
        var totalService = lines.Sum(l => l.ServiceAmount);
        var totalDeposit = lines.Sum(l => l.DepositAmount);
        var netTotal = totalRoom + totalService - totalDeposit;
        var refundDue = netTotal < 0 ? -netTotal : 0m;

        return new InvoiceCalculation(
            paymentDate,
            [.. lines],
            totalRoom,
            totalService,
            totalDeposit,
            netTotal,
            refundDue);
    }
}

