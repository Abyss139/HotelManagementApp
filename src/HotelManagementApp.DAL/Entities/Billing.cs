using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementApp.DAL.Entities;

[Table("HOADON")]
[PrimaryKey(nameof(MaHoaDon))]
public sealed class HoaDon
{
    public int MaHoaDon { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime NgayThanhToan { get; set; }

    [Column(TypeName = "nvarchar(150)")]
    public required string TenKhachHangCoQuan { get; set; }

    [Column(TypeName = "nvarchar(255)")]
    public string? DiaChi { get; set; }

    [Column(TypeName = "decimal(18,0)")]
    public decimal TienPhong { get; set; }

    [Column(TypeName = "decimal(18,0)")]
    public decimal TienDichVu { get; set; }

    [Column(TypeName = "decimal(18,0)")]
    public decimal TienDatCoc { get; set; }

    [Column(TypeName = "decimal(18,0)")]
    public decimal TriGia { get; set; }

    [Column(TypeName = "varchar(50)")]
    public required string TenDangNhap { get; set; }
}

[Table("CT_HOADON")]
[PrimaryKey(nameof(MaHoaDon), nameof(MaPhieuThue))]
[Index(nameof(MaPhieuThue), IsUnique = true)]
public sealed class ChiTietHoaDon
{
    public int MaHoaDon { get; set; }

    public int MaPhieuThue { get; set; }

    public int SoNgayThue { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal DonGiaPhong { get; set; }

    [Column(TypeName = "decimal(4,2)")]
    public decimal TiLePhuThuApDung { get; set; }

    [Column(TypeName = "decimal(4,2)")]
    public decimal HeSoKhachApDung { get; set; }

    [Column(TypeName = "decimal(18,0)")]
    public decimal DonGiaApDung { get; set; }

    [Column(TypeName = "decimal(18,0)")]
    public decimal ThanhTien { get; set; }
}

[Table("BAOCAODOANHTHU")]
[PrimaryKey(nameof(MaBaoCao))]
[Index(nameof(Thang), nameof(Nam), IsUnique = true)]
public sealed class BaoCaoDoanhThu
{
    public int MaBaoCao { get; set; }

    public int Thang { get; set; }

    public int Nam { get; set; }

    [Column(TypeName = "decimal(18,0)")]
    public decimal TongDoanhThu { get; set; }
}

[Table("CT_BAOCAODOANHTHU")]
[PrimaryKey(nameof(MaBaoCao), nameof(MaLoaiPhong))]
public sealed class ChiTietBaoCaoDoanhThu
{
    public int MaBaoCao { get; set; }

    public int MaLoaiPhong { get; set; }

    [Column(TypeName = "decimal(18,0)")]
    public decimal DoanhThu { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal TiLe { get; set; }
}
