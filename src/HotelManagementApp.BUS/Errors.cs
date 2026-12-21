namespace HotelManagementApp.BUS;

public record RowError(int Row, string Field, string Message);

public sealed class ValidationError(string message, RowError[]? errors = null) : Exception(message)
{
    public RowError[] Errors { get; } = errors ?? [];
}

public sealed class ConflictError(string message) : Exception(message);

public sealed class NoChanges() : Exception("Không có thay đổi.");

