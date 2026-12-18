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
    [InlineData("document", 1, true)]
    [InlineData("document", 20, true)]
    [InlineData("document", 21, false)]
    [InlineData("address", 0, true)]
    [InlineData("address", 255, true)]
    [InlineData("address", 256, false)]
    [InlineData("phone", 7, false)]
    [InlineData("phone", 8, true)]
    [InlineData("phone", 14, true)]
    [InlineData("phone", 15, false)]
    public void LengthLimits(string field, int length, bool valid)
    {
        var value = new string('1', length);
        var guest = new GuestInput("Minh", 1, "00123", "0900000000", null);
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
    [InlineData("+84123456789012", true)]
    [InlineData("0900 1234", false)]
    [InlineData("1234567a", false)]
    [InlineData("１２３４５６７８", false)]
    public void PhoneSyntax(string number, bool expected) =>
        Assert.Equal(expected, ScheduleRules.IsValidPhone(number));

    [Fact]
    public void NormalizationPreservesLeadingZeroesAndUnicode()
    {
        var clean = GuestService.Validate(new("  Hồ   Hà ", 1, " 00042 ", " 09000000 ", " Hà   Nội "));
        Assert.Equal(new GuestInput("Hồ Hà", 1, "00042", "09000000", "Hà Nội"), clean);
    }
}
