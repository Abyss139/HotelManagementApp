using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementApp.DAL.Entities;

[Table("NHOMNGUOIDUNG")]
[PrimaryKey(nameof(MaNhom))]
[Index(nameof(TenNhom), IsUnique = true)]
public sealed class NhomNguoiDung
{
    public int MaNhom { get; set; }

    [Column(TypeName = "nvarchar(50)")]
    public required string TenNhom { get; set; }
}

[Table("CHUCNANG")]
[PrimaryKey(nameof(MaChucNang))]
[Index(nameof(TenManHinhDuocLoad), IsUnique = true)]
public sealed class ChucNang
{
    public int MaChucNang { get; set; }

    [Column(TypeName = "nvarchar(100)")]
    public required string TenChucNang { get; set; }

    [Column(TypeName = "varchar(100)")]
    public required string TenManHinhDuocLoad { get; set; }
}

[Table("BANGPHANQUYEN")]
[PrimaryKey(nameof(MaNhom), nameof(MaChucNang))]
public sealed class BangPhanQuyen
{
    public int MaNhom { get; set; }

    public int MaChucNang { get; set; }
}

[Table("NGUOIDUNG")]
[PrimaryKey(nameof(TenDangNhap))]
public sealed class NguoiDung
{
    [Column(TypeName = "varchar(50)")]
    public required string TenDangNhap { get; set; }

    [Column(TypeName = "varchar(255)")]
    public required string MatKhau { get; set; }

    [Column(TypeName = "nvarchar(100)")]
    public required string HoTen { get; set; }

    [Column(TypeName = "varchar(15)")]
    public string? SoDienThoai { get; set; }

    [Column(TypeName = "nvarchar(20)")]
    public required string TrangThai { get; set; }

    public bool YeuCauDoiMatKhau { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime NgayTao { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime NgayCapNhat { get; set; }
}

[Table("NHATKY")]
[PrimaryKey(nameof(MaNhatKy))]
public sealed class NhatKy
{
    // The reference comes first so that summaries still identify the saved record.
    public static string Summary(string text)
    {
        if (text.Length <= 100) return text;
        var end = char.IsHighSurrogate(text[98]) ? 98 : 99;
        return text[..end] + "…";
    }

    public int MaNhatKy { get; set; }

    // Internal recovery copy. Never expose it through the audit list.
    public string? BanSaoPhieuThue { get; set; }

    [Column(TypeName = "varchar(50)")]
    public required string TenDangNhap { get; set; }

    [Column(TypeName = "nvarchar(100)")]
    public required string ThaoTac { get; set; }

    [Column(TypeName = "nvarchar(100)")]
    public required string DoiTuong { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime ThoiGian { get; set; }
}

[Table("NGUOIDUNG_NHOM")]
[PrimaryKey(nameof(TenDangNhap), nameof(MaNhom))]
public sealed class NguoiDungNhom
{
    [Column(TypeName = "varchar(50)")]
    public required string TenDangNhap { get; set; }

    public int MaNhom { get; set; }
}
