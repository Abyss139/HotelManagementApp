using System.Text.RegularExpressions;

namespace HotelManagementApp.BUS;

public record ScheduleEntry(int Id, int RoomId, DateOnly Start, DateOnly? End, bool CheckedIn);

public static class ScheduleRules
{
    public static string Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? "" : Regex.Replace(value.Trim(), @"\s+", " ");

    public const string DocumentHint = "CCCD cần 12 chữ số hoặc hộ chiếu gồm 4–20 ký tự có cả chữ và số.";
    public const string PhoneHint = "Nhập số điện thoại bắt đầu bằng 0 (10–11 chữ số) hoặc mã quốc tế có dấu +.";

    public static bool IsValidDocument(string document) =>
        Regex.IsMatch(document, @"\A(?:[0-9]{12}|(?=[A-Za-z0-9]*[A-Za-z])(?=[A-Za-z0-9]*[0-9])[A-Za-z0-9]{4,20})\z");

    public static bool IsValidPhone(string phone) =>
        Regex.IsMatch(phone, @"\A(?:0[1-9][0-9]{8,9}|\+84[1-9][0-9]{8,9}|\+(?!84)[1-9][0-9]{7,13})\z");

    public static decimal EffectivePrice(decimal currentPrice, decimal? nextPrice, DateOnly? nextDate, DateOnly onDate) =>
        nextPrice.HasValue && nextDate.HasValue && onDate >= nextDate.Value ? nextPrice.Value : currentPrice;

    /// <summary>
    /// Kiểm tra trùng lịch theo khoảng nửa mở [start, end).
    /// Hai khoảng trùng khi startA &lt; endB và startB &lt; endA.
    /// Ngày trả liền kề (endA == startB) không bị coi là trùng.
    /// </summary>
    public static bool Overlaps(DateOnly startA, DateOnly? endA, DateOnly startB, DateOnly? endB)
    {
        var finishA = endA ?? DateOnly.MaxValue;
        var finishB = endB ?? DateOnly.MaxValue;
        return startA < finishB && startB < finishA;
    }

    /// <summary>
    /// Tìm xung đột lịch với các phiếu đặt chưa nhận và lượt đang thuê của cùng phòng.
    /// Phiếu thuê đang mở quá hạn (End &lt;= today hoặc không có ngày trả) khóa phòng đến khi trả phòng thực tế.
    /// </summary>
    public static ScheduleEntry? FindConflict(
        IEnumerable<ScheduleEntry> entries,
        int roomId,
        DateOnly start,
        DateOnly? end,
        int? excludeReservationId,
        DateOnly today)
    {
        foreach (var entry in entries)
        {
            if (entry.RoomId != roomId) continue;
            if (!entry.CheckedIn && excludeReservationId.HasValue && entry.Id == excludeReservationId.Value)
                continue;

            var effectiveEnd = entry.CheckedIn
                ? (entry.End is null || entry.End <= today ? DateOnly.MaxValue : entry.End.Value)
                : (entry.End ?? DateOnly.MaxValue);

            if (Overlaps(start, end, entry.Start, effectiveEnd))
                return entry;
        }

        return null;
    }

    public static string ComputeRoomStatus(
        string dbStatus,
        IEnumerable<ScheduleEntry> entries,
        int roomId,
        DateOnly start,
        DateOnly end,
        DateOnly today)
    {
        var conflict = FindConflict(entries, roomId, start, end, null, today);
        if (conflict is not null)
            return conflict.CheckedIn ? "occupied" : "reserved";

        if (dbStatus == "Đang thuê" && start <= today)
            return "occupied";
        if (dbStatus == "Đang dọn dẹp" && start == today)
            return "cleaning";

        return "available";
    }
}

