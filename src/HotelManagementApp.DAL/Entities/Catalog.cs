using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementApp.DAL.Entities;

[Table("LOAIPHONG")]
[PrimaryKey(nameof(MaLoaiPhong))]
[Index(nameof(TenLoaiPhong), IsUnique = true)]
public sealed class LoaiPhong
{
    public int MaLoaiPhong { get; set; }

    [Column(TypeName = "nvarchar(50)")]
    public required string TenLoaiPhong { get; set; }

    [Column(TypeName = "decimal(18,0)")]
    public decimal DonGia { get; set; }

    [Column(TypeName = "nvarchar(20)")]
    public required string TrangThai { get; set; }

    public DateOnly NgayApDungDonGia { get; set; }

    [Column(TypeName = "decimal(18,0)")]
    public decimal? DonGiaKeTiep { get; set; }

    public DateOnly? NgayDoiGia { get; set; }
}

[Table("PHONG")]
[PrimaryKey(nameof(MaPhong))]
[Index(nameof(TenPhong), IsUnique = true)]
public sealed class Phong
{
    public int MaPhong { get; set; }
    public DateTimeOffset? CleaningStartedAt { get; set; }

    [Column(TypeName = "nvarchar(20)")]
    public required string TenPhong { get; set; }

    public int MaLoaiPhong { get; set; }

    [Column(TypeName = "nvarchar(255)")]
    public string? GhiChu { get; set; }

    [Column(TypeName = "nvarchar(20)")]
    public required string TinhTrang { get; set; }
}

[Table("LOAIKHACH")]
[PrimaryKey(nameof(MaLoaiKhach))]
[Index(nameof(TenLoaiKhach), IsUnique = true)]
public sealed class LoaiKhach
{
    public int MaLoaiKhach { get; set; }

    [Column(TypeName = "nvarchar(50)")]
    public required string TenLoaiKhach { get; set; }

    [Column(TypeName = "decimal(4,2)")]
    public decimal HeSo { get; set; }

    [Column(TypeName = "nvarchar(20)")]
    public required string TrangThai { get; set; }
}

[Table("CT_KHACHHANG")]
[PrimaryKey(nameof(MaKhachHang))]
[Index(nameof(CCCD), IsUnique = true)]
public sealed class KhachHang
{
    public int MaKhachHang { get; set; }

    [Column(TypeName = "nvarchar(100)")]
    public required string HoTen { get; set; }

    public int MaLoaiKhach { get; set; }

    [Column(TypeName = "varchar(20)")]
    public required string CCCD { get; set; }

    [Column(TypeName = "nvarchar(255)")]
    public string? DiaChi { get; set; }

    [Column(TypeName = "varchar(15)")]
    public required string SoDienThoai { get; set; }
}

[Table("DICHVU")]
[PrimaryKey(nameof(MaDichVu))]
[Index(nameof(TenDichVu), IsUnique = true)]
public sealed class DichVu
{
    public int MaDichVu { get; set; }

    [Column(TypeName = "nvarchar(100)")]
    public required string TenDichVu { get; set; }

    [Column(TypeName = "nvarchar(20)")]
    public required string DonViTinh { get; set; }

    [Column(TypeName = "decimal(18,0)")]
    public decimal DonGia { get; set; }

    [Column(TypeName = "nvarchar(20)")]
    public required string TrangThai { get; set; }
}

[Table("PHUTHU")]
[PrimaryKey(nameof(KhachThu), nameof(NgayApDung))]
public sealed class PhuThu
{
    public int KhachThu { get; set; }

    [Column(TypeName = "decimal(4,2)")]
    public decimal TiLePhuThu { get; set; }

    public DateOnly NgayApDung { get; set; }
}

[Table("THAMSO")]
[PrimaryKey(nameof(TenThamSo))]
public sealed class ThamSo
{
    [Column(TypeName = "varchar(50)")]
    public required string TenThamSo { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal GiaTri { get; set; }
}
