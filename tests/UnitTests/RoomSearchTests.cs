using HotelManagementApp.BUS;

namespace UnitTests;

public class RoomSearchTests
{
    private sealed class TestCatalog : IRoomCatalog
    {
        public IReadOnlyList<Room> Rooms { get; } =
        [
            new("101", "A", 150000, "available"),
            new("102", "B", 170000, "occupied")
        ];
    }

    [Theory]
    [InlineData(null, 2)]
    [InlineData("  ", 2)]
    [InlineData(" a ", 1)]
    [InlineData("X", 0)]
    public void MatchesTypeIgnoringCaseAndWhitespace(string? type, int count)
    {
        var search = new RoomSearch(new TestCatalog());
        Assert.Equal(count, search.Find(type).Count());
    }
}
