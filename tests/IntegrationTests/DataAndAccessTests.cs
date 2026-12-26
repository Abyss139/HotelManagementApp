using System.Net;
using System.Net.Http.Json;
using HotelManagementApp.BUS;
using HotelManagementApp.DAL;
using HotelManagementApp.DAL.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using static IntegrationTests.ReliabilityFixture;

namespace IntegrationTests;

[Collection("SQL")]
public sealed partial class ReliabilityTests(ReliabilityFixture fixture) : IClassFixture<ReliabilityFixture>
{
    private readonly ReliabilityFixture f = fixture;

    [SqlTheory]
    [InlineData("guest", "GET", "rooms", 401)]
    [InlineData("guest", "GET", "guests/history", 401)]
    [InlineData("guest", "GET", "access/audit", 401)]
    [InlineData("guest", "GET", "invoices", 401)]
    [InlineData("guest", "POST", "reservations", 400)]
    [InlineData("desk", "POST", "access/accounts", 403)]
    [InlineData("desk", "PUT", "access/roles/3", 403)]
    [InlineData("desk", "POST", "rooms/batch", 403)]
    [InlineData("desk", "PUT", "rules/max-guests", 403)]
    [InlineData("admin", "GET", "guests", 403)]
    [InlineData("admin", "GET", "reservations", 403)]
    [InlineData("admin", "GET", "stays/import/template", 403)]
    [InlineData("admin", "POST", "invoices", 403)]
    [InlineData("admin", "GET", "revenue-reports", 403)]
    [InlineData("desk", "POST", "session/role", 403)]
    public async Task AccessMatrix(string user, string method, string route, int expected)
    {
        var client = user switch { "desk" => f.A, "admin" => f.Admin, _ => f.Anonymous };
        using var request = new HttpRequestMessage(new HttpMethod(method), "/api/" + route);
        if (method != "GET") request.Content = JsonContent.Create(new { role = 1 });
        using var response = await client.SendAsync(request);
        Assert.Equal(expected, (int)response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [SqlTheory]
    [InlineData("UPDATE LOAIPHONG SET DonGia=0 WHERE MaLoaiPhong=1", "CK_LoaiPhong")]
    [InlineData("UPDATE LOAIPHONG SET DonGiaKeTiep=100, NgayDoiGia=NULL WHERE MaLoaiPhong=2", "CK_LoaiPhong")]
    [InlineData("UPDATE LOAIKHACH SET HeSo=0 WHERE MaLoaiKhach=1", "CK_LoaiKhach")]
    [InlineData("UPDATE LOAIKHACH SET TrangThai=N'Invalid' WHERE MaLoaiKhach=2", "CK_LoaiKhach")]
    [InlineData("UPDATE THAMSO SET GiaTri=1.5 WHERE TenThamSo='SoKhachToiDa'", "CK_ThamSo")]
    [InlineData("UPDATE THAMSO SET GiaTri=0 WHERE TenThamSo='SoKhachToiDa'", "CK_ThamSo")]
    [InlineData("UPDATE PHUTHU SET TiLePhuThu=1.01 WHERE KhachThu=3", "CK_PhuThu")]
    [InlineData("UPDATE PHUTHU SET TiLePhuThu=-1 WHERE KhachThu=3", "CK_PhuThu")]
    [InlineData("UPDATE PHUTHU SET KhachThu=1 WHERE KhachThu=3", "CK_PhuThu")]
    [InlineData("UPDATE NGUOIDUNG SET TrangThai=N'Invalid' WHERE TenDangNhap='desk_a'", "CK_NguoiDung")]
    [InlineData("UPDATE PHONG SET TinhTrang=N'Invalid' WHERE MaPhong=@room", "CK_Phong")]
    [InlineData("UPDATE PHONG SET MaLoaiPhong=-1 WHERE MaPhong=@room", "FK_")]
    [InlineData("INSERT DICHVU(TenDichVu,DonViTinh,DonGia,TrangThai) VALUES ('Invalid','x',0,N'Đang cung cấp')", "CK_DichVu")]
    [InlineData("INSERT NHATKY(TenDangNhap,ThaoTac,DoiTuong,ThoiGian) VALUES ('unknown','test','x',GETDATE())", "FK_")]
    [InlineData("INSERT HOADON(NgayThanhToan,TenKhachHangCoQuan,TienPhong,TienDichVu,TienDatCoc,TriGia,TenDangNhap) VALUES (GETDATE(),'test',100,10,5,200,'desk_a')", "CK_HoaDon")]
    [InlineData("INSERT BAOCAODOANHTHU(Thang,Nam,TongDoanhThu) VALUES (13,2026,0)", "CK_BaoCaoDoanhThu")]
    public async Task DatabaseRejectsInvalidWrite(string sql, string constraint)
    {
        var room = await f.Room();
        await using var conn = new SqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync();
        await using var cmd = new SqlCommand(sql, conn, tx);
        cmd.Parameters.AddWithValue("@room", room.MaPhong);
        var failure = await Assert.ThrowsAsync<SqlException>(() => cmd.ExecuteNonQueryAsync());
        Assert.Equal(547, failure.Number);
        Assert.Contains(constraint, failure.Message, StringComparison.OrdinalIgnoreCase);
        await tx.RollbackAsync();
    }

    [SqlFact]
    public async Task InvoiceTriggersBlockDirectUpdateAndDelete()
    {
        var stay = await f.Occupied();
        var invoice = await Post<InvoiceDetailDto>(f.B, "invoices",
            new InvoiceCreateInput([stay.Id], "Trigger Test", null, IsOrganization: true));

        await using var conn = new SqlConnection(f.Connection);
        await conn.OpenAsync();

        foreach (var sql in new[]
        {
            $"UPDATE HOADON SET TriGia = 0 WHERE MaHoaDon = {invoice.Id}",
            $"DELETE FROM HOADON WHERE MaHoaDon = {invoice.Id}",
            $"UPDATE CT_HOADON SET ThanhTien = 0 WHERE MaHoaDon = {invoice.Id}",
            $"DELETE FROM CT_HOADON WHERE MaHoaDon = {invoice.Id}"
        })
        {
            await using var tx = (SqlTransaction)await conn.BeginTransactionAsync();
            await using var cmd = new SqlCommand(sql, conn, tx);
            var ex = await Assert.ThrowsAsync<SqlException>(() => cmd.ExecuteNonQueryAsync());
            Assert.Equal(50001, ex.Number);
            await tx.RollbackAsync();
        }
    }
}
