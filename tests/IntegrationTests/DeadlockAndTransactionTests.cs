using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Net.Http.Json;
using HotelManagementApp.BUS;
using HotelManagementApp.DAL;
using HotelManagementApp.DAL.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using static IntegrationTests.ReliabilityFixture;

namespace IntegrationTests;

public sealed partial class ReliabilityTests
{
    private sealed class Warnings : ILogger<FrontDeskStore>
    {
        public List<string> Messages { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel level) => level >= LogLevel.Warning;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? error,
            Func<TState, Exception?, string> format) => Messages.Add(format(state, error));
    }

    // The application already holds an update lock on the room. Lock a second room
    // in reverse order in a different connection, only in this disposable test database.
    private sealed class LockCycle(ReliabilityFixture fixture, int room, int other, int failures)
        : SaveChangesInterceptor
    {
        public int Attempts { get; private set; }

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData data, InterceptionResult<int> result, CancellationToken token = default)
        {
            var db = data.Context!;
            if (!db.ChangeTracker.Entries<NhatKy>().Any(x => x.State == EntityState.Added) ||
                ++Attempts > failures) return result;
            await using var competitor = fixture.Context();
            await using var tx = await competitor.Database.BeginTransactionAsync(token);
            await competitor.Database.ExecuteSqlRawAsync("SET DEADLOCK_PRIORITY HIGH", token);
            await competitor.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT * FROM PHONG WITH (UPDLOCK,HOLDLOCK) WHERE MaPhong={other}", token);
            var wait = competitor.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT * FROM PHONG WITH (UPDLOCK,HOLDLOCK) WHERE MaPhong={room}", token);
            try
            {
                await db.Database.ExecuteSqlInterpolatedAsync(
                    $"SELECT * FROM PHONG WITH (UPDLOCK,HOLDLOCK) WHERE MaPhong={other}", token);
            }
            finally
            {
                await wait;
            }
            return result;
        }
    }

    [SqlTheory]
    [InlineData("booking", 1)]
    [InlineData("checkin", 1)]
    [InlineData("booking", 2)]
    [InlineData("booking", 3)]
    public async Task RealDeadlockRetriesOnlyTheVictim(string action, int failures)
    {
        var room = await f.Room();
        var cycle = new LockCycle(f, room.MaPhong, (await f.Room()).MaPhong, failures);
        var log = new Warnings();
        await using var db = f.Context(cycle);
        var store = new FrontDeskStore(db, log);
        var booking = Booking(room.MaPhong);
        var stay = Stay(room.MaPhong);
        var document = action == "booking" ? booking.Guest.Document : stay.Guests[0].Document;
        Task Apply() => action == "booking" ? store.CreateReservation("desk_a", booking, Today)
            : store.CheckIn("desk_a", stay, Today);
        if (failures == 3) await Assert.ThrowsAsync<ConflictError>(Apply);
        else await Apply();
        Assert.Equal(Math.Min(failures + 1, 3), cycle.Attempts);
        Assert.Equal(failures, log.Messages.Count);
        Assert.All(log.Messages, m =>
        {
            Assert.Contains("1205", m);
            Assert.DoesNotContain(document, m);
        });
        await using var verify = f.Context();
        int expected = failures == 3 ? 0 : 1;
        Assert.Equal(expected, await verify.Set<NhatKy>().CountAsync(x => x.DoiTuong.EndsWith(room.TenPhong)));
        Assert.Equal(expected, await verify.Set<KhachHang>().CountAsync(x => x.CCCD == document));
        Assert.Equal(expected, action == "booking"
            ? await verify.Set<PhieuDatPhong>().CountAsync(x => x.MaPhong == room.MaPhong)
            : await verify.Set<PhieuThue>().CountAsync(x => x.MaPhong == room.MaPhong));
    }

    [SqlTheory]
    [InlineData("guest")]
    [InlineData("service")]
    [InlineData("roomType")]
    [InlineData("guestType")]
    [InlineData("stay")]
    [InlineData("booking")]
    public async Task MissingAuditActorRollsBackEntireOperation(string action)
    {
        var room = await f.Room();
        var key = Key();
        const string actor = "absent";
        await using var db = f.Context();
        var desk = new FrontDeskStore(db);
        Task Apply() => action switch
        {
            "guest" => new GuestStore(db).CreateGuest(actor, Guest(key)),
            "service" => new ServiceStore(db).CreateService(actor, new(key, "chai", 1000)),
            "roomType" => new RulesStore(db).CreateRoomType(actor, new(key, 100000), Today),
            "guestType" => new RulesStore(db).CreateGuestType(actor, new(key, 1)),
            "stay" => desk.CheckIn(actor, Stay(room.MaPhong) with { Guests = [new("Test", 1, key, "0900000000", "HN")] }, Today),
            "booking" => desk.CreateReservation(actor, Booking(room.MaPhong) with { Guest = new("Test", key, "0900000000") }, Today),
            _ => throw new ArgumentException(action)
        };
        var failure = await Assert.ThrowsAsync<DbUpdateException>(Apply);
        var sql = Assert.IsType<SqlException>(failure.GetBaseException());
        Assert.Equal(547, sql.Number);
        Assert.Contains("NHATKY", sql.Message, StringComparison.OrdinalIgnoreCase);
        await using var verify = f.Context();
        Assert.False(await verify.Set<KhachHang>().AnyAsync(x => x.CCCD == key));
        Assert.False(await verify.Set<DichVu>().AnyAsync(x => x.TenDichVu == key));
        Assert.False(await verify.Set<LoaiPhong>().AnyAsync(x => x.TenLoaiPhong == key));
        Assert.False(await verify.Set<LoaiKhach>().AnyAsync(x => x.TenLoaiKhach == key));
        Assert.False(await verify.Set<PhieuThue>().AnyAsync(x => x.MaPhong == room.MaPhong));
        Assert.False(await verify.Set<PhieuDatPhong>().AnyAsync(x => x.MaPhong == room.MaPhong));
        Assert.Equal("Trống", (await verify.Set<Phong>().FindAsync(room.MaPhong))!.TinhTrang);
    }
}
