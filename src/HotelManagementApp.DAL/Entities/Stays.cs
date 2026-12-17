using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementApp.DAL.Entities;

[Table("PHIEUDATPHONG")]
[PrimaryKey(nameof(MaDatPhong))]
public sealed class PhieuDatPhong
{
    public int MaDatPhong { get; set; }

    public int MaKhachHang { get; set; }

    public int MaPhong { get; set; }

    public int SoKhachDuKien { get; set; }

    public DateOnly NgayNhanDuKien { get; set; }

    public DateOnly NgayTraDuKien { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime NgayLap { get; set; }

    [Column(TypeName = "decimal(18,0)")]
    public decimal TienDatCoc { get; set; }

    [Column(TypeName = "nvarchar(255)")]
    public string? GhiChu { get; set; }

    [Column(TypeName = "nvarchar(20)")]
    public required string TrangThai { get; set; }
}

[Table("PHIEUTHUE")]
[PrimaryKey(nameof(MaPhieuThue))]
public sealed class PhieuThue
{
    public int MaPhieuThue { get; set; }

    public int MaPhong { get; set; }

    public DateOnly NgayBatDauThue { get; set; }

    public int? MaDatPhong { get; set; }

    [Column(TypeName = "nvarchar(20)")]
    public required string TinhTrang { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal DonGiaPhong { get; set; }

    public DateOnly? NgayTraDuKien { get; set; }

    public int MaLoaiPhong { get; set; }
}

[Table("CT_PHIEUTHUE")]
[PrimaryKey(nameof(MaPhieuThue), nameof(MaKhachHang))]
public sealed class ChiTietPhieuThue
{
    public int MaPhieuThue { get; set; }

    public int MaKhachHang { get; set; }
}

[Table("CT_SUDUNGDICHVU")]
[PrimaryKey(nameof(MaSuDung))]
public sealed class SuDungDichVu
{
    public int MaSuDung { get; set; }

    public int MaPhieuThue { get; set; }

    public int MaDichVu { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime NgaySuDung { get; set; }

    public int SoLuong { get; set; }

    [Column(TypeName = "decimal(18,0)")]
    public decimal DonGiaSuDung { get; set; }

    [Column(TypeName = "decimal(18,0)")]
    public decimal ThanhTien { get; set; }
}
