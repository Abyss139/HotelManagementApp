namespace HotelManagementApp.BUS;

public record Room(string Number, string Type, decimal Price, string Status);

public interface IRoomCatalog
{
    IReadOnlyList<Room> Rooms { get; }
}

public class RoomSearch(IRoomCatalog catalog)
{
    public IEnumerable<Room> Find(string? type)
    {
        if (string.IsNullOrWhiteSpace(type))
            return catalog.Rooms;

        var roomType = type.Trim();
        return catalog.Rooms.Where(room =>
            string.Equals(room.Type, roomType, StringComparison.OrdinalIgnoreCase));
    }
}
