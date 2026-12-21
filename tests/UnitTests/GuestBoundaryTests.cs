using HotelManagementApp.BUS;

namespace UnitTests;

public sealed class GuestBoundaryTests
{
    [Theory]
    [InlineData("name", 0, false)]
    [InlineData("name", 1, true)]
    [InlineData("name", 100, true)]
    [InlineData("name", 101, false)]
    [InlineData("document", 0, false)]
    [InlineData("document", 1, false)]
    [InlineData("document", 12, true)]
    [InlineData("document", 20, false)]
    [InlineData("document", 21, false)]
    [InlineData("address", 0, true)]
    [InlineData("address", 255, true)]
    [InlineData("address", 256, false)]
    [InlineData("phone", 7, false)]
    [InlineData("phone", 8, false)]
    [InlineData("phone", 14, false)]
    [InlineData("phone", 15, false)]
    public void LengthLimits(string field, int length, bool valid)
    {
        var value = new string('1', length);
        var guest = new GuestInput("Minh", 1, "001234567890", "0900000000", null);
        guest = field switch
        {
            "name" => guest with { Name = value },
            "document" => guest with { Document = value },
            "address" => guest with { Address = value },
            "phone" => guest with { Phone = value },
            _ => throw new ArgumentException(field)
        };
        if (valid)
            Assert.Equal(guest with { Address = length == 0 ? null : guest.Address }, GuestService.Validate(guest));
        else
            Assert.Equal(field, Assert.Single(Assert.Throws<ValidationError>(() => GuestService.Validate(guest)).Errors).Field);
    }

    [Theory]
    [InlineData("+84123456789012", false)]
    [InlineData("0900000000", true)]
    [InlineData("+84900000000", true)]
    [InlineData("+12025550123", true)]
    [InlineData("0900 1234", false)]
    [InlineData("1234567a", false)]
    [InlineData("１２３４５６７８", false)]
    public void PhoneSyntax(string number, bool expected) =>
        Assert.Equal(expected, ScheduleRules.IsValidPhone(number));

    [Theory]
    [InlineData("P12345678", true)]
    [InlineData("AB01", true)]
    [InlineData("ABC!", false)]
    [InlineData("12345678901", false)]
    [InlineData("1234567890123", false)]
    [InlineData("AB000000000000000000", true)]
    public void DocumentSyntax(string value, bool valid) =>
        Assert.Equal(valid, ScheduleRules.IsValidDocument(value));

    [Fact]
    public void HotelBusinessDateChangesAtSeventeenUtc()
    {
        var midnight = new DateTime(2026, 12, 31, 17, 0, 0);
        Assert.Equal(new DateTime(2027, 1, 1), RoomService.VietnamTime(midnight));
        Assert.Equal(31, RoomService.VietnamTime(midnight.AddSeconds(-1)).Day);
    }

    [Fact]
    public void NormalizationPreservesLeadingZeroesAndUnicode()
    {
        var clean = GuestService.Validate(new("  Hồ   Hà ", 1, " 000420000000 ", " 0900000000 ", " Hà   Nội "));
        Assert.Equal(new GuestInput("Hồ Hà", 1, "000420000000", "0900000000", "Hà Nội"), clean);
    }
}
