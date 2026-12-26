using HotelManagementApp.BUS;

namespace UnitTests;

public class Phase5RulesReportTests
{
    [Fact]
    public void RevenueCalculatorMatchesAcceptance732500AndPercentages()
    {
        var types = new (int, string)[] { (1, "A"), (2, "B"), (3, "C") };
        var byType = new Dictionary<int, decimal> { [1] = 562500m, [2] = 170000m };

        var (total, lines) = RevenueCalculator.Compute(types, byType);

        Assert.Equal(732500m, total);
        Assert.Equal(562500m, lines[0].Revenue);
        Assert.Equal(76.79m, lines[0].Percentage);
        Assert.Equal(170000m, lines[1].Revenue);
        Assert.Equal(23.21m, lines[1].Percentage);
        Assert.Equal(0m, lines[2].Revenue);
        Assert.Equal(0m, lines[2].Percentage);
    }

    [Fact]
    public void RevenueCalculatorHandlesZeroRevenueMonthWithoutDivideByZero()
    {
        var types = new (int, string)[] { (1, "A"), (2, "B"), (3, "C") };
        var (total, lines) = RevenueCalculator.Compute(types, new Dictionary<int, decimal>());

        Assert.Equal(0m, total);
        Assert.All(lines, l =>
        {
            Assert.Equal(0m, l.Revenue);
            Assert.Equal(0m, l.Percentage);
        });
    }

    [Fact]
    public async Task SurchargeBatchRejectsOutOfRangeDuplicateAndPastDates()
    {
        var store = new SpyRulesStore(maxGuests: 3);
        var service = new RulesService(store);
        var today = new DateOnly(2026, 12, 18);

        var ex = await Assert.ThrowsAsync<ValidationError>(() => service.SaveSurchargesBatch("director",
        [
            new(4, 25m, today.AddDays(1)),   // exceeds maxGuests 3
            new(3, 120m, today.AddDays(1)),  // > 100%
            new(3, 25m, today.AddDays(-1)),  // past date
            new(2, 10m, today.AddDays(2)),
            new(2, 15m, today.AddDays(2))    // duplicate with row 4
        ], today));

        Assert.False(store.Saved);
        Assert.Contains(ex.Errors, e => e.Row == 1 && e.Field == "guestOrder");
        Assert.Contains(ex.Errors, e => e.Row == 2 && e.Field == "ratePercent");
        Assert.Contains(ex.Errors, e => e.Row == 3 && e.Field == "effectiveDate");
        Assert.Contains(ex.Errors, e => e.Row == 5 && e.Field == "guestOrder");
    }

    [Fact]
    public async Task RoomTypeRejectsNextPriceDateOnToday()
    {
        var service = new RulesService(new SpyRulesStore(maxGuests: 3));
        var today = new DateOnly(2026, 12, 18);

        var ex = await Assert.ThrowsAsync<ValidationError>(() => service.CreateRoomType(
            "director", new("VIP", 300000m, "Đang áp dụng", 350000m, today), today));

        Assert.Contains("sau hôm nay", ex.Message);
    }

    private sealed class SpyRulesStore(int maxGuests) : IRulesStore
    {
        public bool Saved { get; private set; }
        public Task<RulesSnapshotDto> GetRules(DateOnly today) =>
            Task.FromResult(new RulesSnapshotDto([], [], maxGuests, []));
        public Task<RoomTypeDto> CreateRoomType(string actor, RoomTypeInput input, DateOnly today) => throw new NotImplementedException();
        public Task<RoomTypeDto> UpdateRoomType(string actor, int id, RoomTypeInput input, DateOnly today) => throw new NotImplementedException();
        public Task<GuestTypeDto> CreateGuestType(string actor, GuestTypeInput input) => throw new NotImplementedException();
        public Task<GuestTypeDto> UpdateGuestType(string actor, int id, GuestTypeInput input) => throw new NotImplementedException();
        public Task<int> UpdateMaxGuests(string actor, int max) => throw new NotImplementedException();
        public Task<SurchargeDto[]> SaveSurchargesBatch(string actor, SurchargeBatchItem[] items, DateOnly today)
        {
            Saved = true;
            return Task.FromResult(Array.Empty<SurchargeDto>());
        }
    }
}

