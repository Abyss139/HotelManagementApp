using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;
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
    // Cut only the test connection after the SQL writes and immediately before COMMIT.
    private sealed class DisconnectBeforeCommit : DbTransactionInterceptor
    {
        public int Attempts { get; private set; }
        public override async ValueTask<InterceptionResult> TransactionCommittingAsync(
            DbTransaction transaction, TransactionEventData eventData, InterceptionResult result,
            CancellationToken cancellationToken = default)
        {
            Attempts++;
            await transaction.Connection!.CloseAsync();
            throw new IOException("Test connection closed before commit.");
        }
    }

    [SqlTheory]
    [InlineData("guest")]
    [InlineData("service")]
    [InlineData("booking")]
    [InlineData("edit")]
    [InlineData("walkin")]
    [InlineData("usage")]
    [InlineData("checkout")]
    [InlineData("cancel")]
    [InlineData("batch")]
    [InlineData("report")]
    public async Task DisconnectBeforeCommitRestoresBusinessStateAndAudit(string action)
    {
        var room = await f.Room();
        var stay = action is "usage" or "checkout" or "cancel" ? await f.Occupied() : null;
        var service = action == "usage" ? await f.Service() : null;
        var input = Booking(room.MaPhong);
        var saved = action == "edit" ? await Post<ReservationDto>(f.A, "reservations", input) : null;
        var key = Key();
        var cut = new DisconnectBeforeCommit();
        await using var db = f.Context(cut);
        var desk = new FrontDeskStore(db);
        const string actor = "desk_a";
        var before = await Counts();
        Task Apply() => action switch
        {
            "guest" => new GuestStore(db).CreateGuest(actor, Guest("T1" + key)),
            "service" => new ServiceStore(db).CreateService("admin", new(key, "chai", 10000)),
            "booking" => desk.CreateReservation(actor, input, Today),
            "edit" => desk.UpdateReservation(actor, saved!.Id, input with { Deposit = 50000 }, Today),
            "walkin" => desk.CheckIn(actor, Stay(room.MaPhong), Today),
            "usage" => new ServiceStore(db).RecordUsage(actor, stay!.Id, new(service!.Id, 1)),
            "checkout" => new InvoiceStore(db).CreateInvoice(actor, new([stay!.Id], stay.Guests[0].Name, stay.Guests[0].Address), Today),
            "cancel" => desk.CancelStay("admin", stay!.Id, "Test"),
            "batch" => new RoomStore(db).CreateBatch("admin", [new(key, 1, null), new(Key(), 2, null)], Today),
            "report" => new ReportStore(db).Generate(actor, 1, 2019),
            _ => throw new ArgumentException(action)
        };
        await Assert.ThrowsAsync<IOException>(Apply);
        Assert.Equal(1, cut.Attempts);
        Assert.Equal(before, await Counts());
        await using var verify = f.Context();
        Assert.Equal("Trống", (await verify.Set<Phong>().FindAsync(room.MaPhong))!.TinhTrang);
        if (saved != null)
            Assert.Equal(0m, (await verify.Set<PhieuDatPhong>().FindAsync(saved.Id))!.TienDatCoc);
        if (stay != null)
        {
            Assert.Equal("Đang thuê", (await verify.Set<Phong>().FindAsync(stay.RoomId))!.TinhTrang);
            Assert.Equal("Đang thuê", (await verify.Set<PhieuThue>().FindAsync(stay.Id))!.TinhTrang);
            Assert.True(await verify.Set<ChiTietPhieuThue>().AnyAsync(x => x.MaPhieuThue == stay.Id));
        }

        async Task<int[]> Counts()
        {
            await using var snapshot = f.Context();
            return [
                await snapshot.Set<NhatKy>().CountAsync(), await snapshot.Set<Phong>().CountAsync(),
                await snapshot.Set<KhachHang>().CountAsync(), await snapshot.Set<PhieuDatPhong>().CountAsync(),
                await snapshot.Set<PhieuThue>().CountAsync(), await snapshot.Set<ChiTietPhieuThue>().CountAsync(),
                await snapshot.Set<DichVu>().CountAsync(), await snapshot.Set<SuDungDichVu>().CountAsync(),
                await snapshot.Set<HoaDon>().CountAsync(), await snapshot.Set<ChiTietHoaDon>().CountAsync(),
                await snapshot.Set<BaoCaoDoanhThu>().CountAsync(), await snapshot.Set<ChiTietBaoCaoDoanhThu>().CountAsync()
            ];
        }
    }
}
