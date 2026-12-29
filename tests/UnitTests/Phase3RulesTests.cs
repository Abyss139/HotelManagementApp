using HotelManagementApp.BUS;

namespace UnitTests;

public class Phase3RulesTests
{
    [Fact]
    public void HalfOpenScheduleAllowsBackToBackAndBlocksOverlap()
    {
        var today = new DateOnly(2026, 12, 18);
        var entries = new[]
        {
            new ScheduleEntry(1, 101, new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 22), false)
        };

        // Back-to-back [22, 24) does not conflict with [20, 22)
        Assert.Null(ScheduleRules.FindConflict(entries, 101, new(2026, 12, 22), new(2026, 12, 24), null, today));
        Assert.Null(ScheduleRules.FindConflict(entries, 101, new(2026, 12, 18), new(2026, 12, 20), null, today));

        // Overlapping [21, 23) conflicts
        Assert.NotNull(ScheduleRules.FindConflict(entries, 101, new(2026, 12, 21), new(2026, 12, 23), null, today));

        // Editing self excludes reservation id 1
        Assert.Null(ScheduleRules.FindConflict(entries, 101, new(2026, 12, 21), new(2026, 12, 23), 1, today));
    }

    [Fact]
    public void OverdueOrOpenEndedActiveStayBlocksNewBooking()
    {
        var today = new DateOnly(2026, 12, 18);
        var overdueStay = new[]
        {
            new ScheduleEntry(5, 101, new DateOnly(2026, 12, 15), new DateOnly(2026, 12, 17), true)
        };

        // Overdue stay still occupying room blocks check-in/booking from today onward
        Assert.NotNull(ScheduleRules.FindConflict(overdueStay, 101, today, today.AddDays(2), null, today));
    }

    [Fact]
    public void EffectivePriceSwitchesOnEffectiveDate()
    {
        var effective = new DateOnly(2027, 1, 1);
        Assert.Equal(150000m, ScheduleRules.EffectivePrice(150000m, 180000m, effective, new(2026, 12, 31)));
        Assert.Equal(180000m, ScheduleRules.EffectivePrice(150000m, 180000m, effective, new(2027, 1, 1)));
    }

    [Fact]
    public async Task BatchRoomsRejectsInBatchDuplicateWithoutCallingStore()
    {
        var store = new SpyRoomStore();
        var service = new RoomService(store);

        var ex = await Assert.ThrowsAsync<ValidationError>(() => service.CreateBatch("director",
        [
            new(" 101 ", 1, null),
            new("101", 2, null)
        ]));

        Assert.False(store.Called);
        Assert.Contains(ex.Errors, e => e.Row == 2 && e.Field == "number");
    }

    [Fact]
    public void GuestValidationPreservesLeadingZerosAndRejectsInvalidPhone()
    {
        var valid = GuestService.Validate(new("  Nguyễn   An ", 1, "001234567890", "0901234567", " Đà Nẵng "));
        Assert.Equal("Nguyễn An", valid.Name);
        Assert.Equal("001234567890", valid.Document);
        Assert.Equal("0901234567", valid.Phone);
        Assert.Equal("Đà Nẵng", valid.Address);

        Assert.Throws<ValidationError>(() =>
            GuestService.Validate(new("An", 1, "001234567890", "abc", null)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public async Task ReservationRejectsGuestCountOutsideLimit(int count)
    {
        var service = new FrontDeskService(new StubFrontDeskStore(maxGuests: 3));
        var today = new DateOnly(2026, 12, 18);

        await Assert.ThrowsAsync<ValidationError>(() => service.CreateReservation("reception",
            new(1, today, today.AddDays(1), count, 0, null, new("An", "001234567890", "0901234567")), today));
    }

    [Fact]
    public async Task CheckInRejectsDuplicateDocumentInSameStay()
    {
        var service = new FrontDeskService(new StubFrontDeskStore(maxGuests: 3));
        var today = new DateOnly(2026, 12, 18);

        var ex = await Assert.ThrowsAsync<ValidationError>(() => service.CheckIn("reception",
            new(1, today, today.AddDays(1), null,
            [
                new("Khách A", 1, "001122334455", "0901111111", "HCM"),
                new("Khách B", 1, "001122334455", "0902222222", "HCM")
            ]), today));

        Assert.Contains(ex.Errors, e => e.Row == 2 && e.Field == "document");
    }

    [Fact]
    public async Task CheckInRejectsExpectedEndEqualToStart()
    {
        var service = new FrontDeskService(new StubFrontDeskStore(maxGuests: 3));
        var today = new DateOnly(2026, 12, 18);

        var ex = await Assert.ThrowsAsync<ValidationError>(() => service.CheckIn("reception",
            new(1, today, today, null,
            [new("Khách A", 1, "001122334455", "0901111111", "HCM")]), today));

        Assert.Contains(ex.Errors, e => e.Field == "end");
    }

    private sealed class SpyRoomStore : IRoomStore
    {
        public Task FinishCleaning(string actor, int id, DateTimeOffset? startedAt) => throw new NotSupportedException();
        public bool Called { get; private set; }
        public Task<RoomTypeDto[]> RoomTypes() => Task.FromResult(Array.Empty<RoomTypeDto>());
        public Task<RoomItem[]> QueryRooms(RoomQuery query, DateOnly today) => Task.FromResult(Array.Empty<RoomItem>());
        public Task<RoomItem[]> CreateBatch(string actor, RoomBatchItem[] items, DateOnly today)
        {
            Called = true;
            return Task.FromResult(Array.Empty<RoomItem>());
        }
    }

    private sealed class StubFrontDeskStore(int maxGuests) : IFrontDeskStore
    {
        public Task CancelStay(string actor, int id, string reason) => throw new NotImplementedException();
        public Task<int> MaxGuestsPerRoom() => Task.FromResult(maxGuests);
        public Task<ReservationDto[]> ListReservations() => throw new NotImplementedException();
        public Task<ReservationDto> CreateReservation(string actor, ReservationInput input, DateOnly today) => throw new NotImplementedException();
        public Task<ReservationDto> UpdateReservation(string actor, int id, ReservationInput input, DateOnly today) => throw new NotImplementedException();
        public Task<StayDto[]> ListStays() => throw new NotImplementedException();
        public Task<StayDto> CheckIn(string actor, StayInput input, DateOnly today) => throw new NotImplementedException();
        public Task<ExcelImportPreview> PreviewExcel(ExcelStayRow[] rows, DateOnly today) => throw new NotImplementedException();
        public Task<StayDto[]> CommitExcel(string actor, ExcelStayRow[] rows, DateOnly today) => throw new NotImplementedException();
    }
}

