using System.Text.Json;
using HotelManagementApp.BUS;

namespace HotelManagementApp.DAL;

public sealed class DemoRoomCatalog : IRoomCatalog
{
    public IReadOnlyList<Room> Rooms { get; }

    public DemoRoomCatalog()
    {
        using var data = typeof(DemoRoomCatalog).Assembly.GetManifestResourceStream(
            typeof(DemoRoomCatalog), "Data.rooms.json")
            ?? throw new InvalidOperationException("Missing demo room data.");
        Rooms = JsonSerializer.Deserialize<Room[]>(data, JsonSerializerOptions.Web)
            ?? throw new InvalidDataException("Invalid demo room data.");
    }
}
