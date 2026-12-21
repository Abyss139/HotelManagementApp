using HotelManagementApp.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementApp.DAL;

public sealed class HotelDbContext(DbContextOptions<HotelDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Phong>().HasOne<LoaiPhong>().WithMany()
            .HasForeignKey(x => x.MaLoaiPhong).OnDelete(DeleteBehavior.Restrict);
        model.Entity<KhachHang>().HasOne<LoaiKhach>().WithMany()
            .HasForeignKey(x => x.MaLoaiKhach).OnDelete(DeleteBehavior.Restrict);
        model.Entity<PhieuDatPhong>().HasOne<KhachHang>().WithMany()
            .HasForeignKey(x => x.MaKhachHang).OnDelete(DeleteBehavior.Restrict);
        model.Entity<PhieuDatPhong>().HasOne<Phong>().WithMany()
            .HasForeignKey(x => x.MaPhong).OnDelete(DeleteBehavior.Restrict);
        model.Entity<PhieuThue>().HasOne<Phong>().WithMany()
            .HasForeignKey(x => x.MaPhong).OnDelete(DeleteBehavior.Restrict);
        model.Entity<PhieuThue>().HasOne<PhieuDatPhong>().WithMany()
            .HasForeignKey(x => x.MaDatPhong).OnDelete(DeleteBehavior.Restrict);
        model.Entity<PhieuThue>().HasOne<LoaiPhong>().WithMany()
            .HasForeignKey(x => x.MaLoaiPhong).OnDelete(DeleteBehavior.Restrict);
        model.Entity<ChiTietPhieuThue>().HasOne<PhieuThue>().WithMany()
            .HasForeignKey(x => x.MaPhieuThue).OnDelete(DeleteBehavior.Restrict);
        model.Entity<ChiTietPhieuThue>().HasOne<KhachHang>().WithMany()
            .HasForeignKey(x => x.MaKhachHang).OnDelete(DeleteBehavior.Restrict);
        model.Entity<SuDungDichVu>().HasOne<PhieuThue>().WithMany()
            .HasForeignKey(x => x.MaPhieuThue).OnDelete(DeleteBehavior.Restrict);
        model.Entity<SuDungDichVu>().HasOne<DichVu>().WithMany()
            .HasForeignKey(x => x.MaDichVu).OnDelete(DeleteBehavior.Restrict);
        model.Entity<HoaDon>().HasOne<NguoiDung>().WithMany()
            .HasForeignKey(x => x.TenDangNhap).OnDelete(DeleteBehavior.Restrict);
        model.Entity<ChiTietHoaDon>().HasOne<HoaDon>().WithMany()
            .HasForeignKey(x => x.MaHoaDon).OnDelete(DeleteBehavior.Restrict);
        model.Entity<ChiTietHoaDon>().HasOne<PhieuThue>().WithMany()
            .HasForeignKey(x => x.MaPhieuThue).OnDelete(DeleteBehavior.Restrict);
        model.Entity<ChiTietBaoCaoDoanhThu>().HasOne<BaoCaoDoanhThu>().WithMany()
            .HasForeignKey(x => x.MaBaoCao).OnDelete(DeleteBehavior.Restrict);
        model.Entity<ChiTietBaoCaoDoanhThu>().HasOne<LoaiPhong>().WithMany()
            .HasForeignKey(x => x.MaLoaiPhong).OnDelete(DeleteBehavior.Restrict);
        model.Entity<BangPhanQuyen>().HasOne<NhomNguoiDung>().WithMany()
            .HasForeignKey(x => x.MaNhom).OnDelete(DeleteBehavior.Restrict);
        model.Entity<BangPhanQuyen>().HasOne<ChucNang>().WithMany()
            .HasForeignKey(x => x.MaChucNang).OnDelete(DeleteBehavior.Restrict);
        model.Entity<NhatKy>().HasOne<NguoiDung>().WithMany()
            .HasForeignKey(x => x.TenDangNhap).OnDelete(DeleteBehavior.Restrict);
        model.Entity<NguoiDungNhom>().HasOne<NguoiDung>().WithMany()
            .HasForeignKey(x => x.TenDangNhap).OnDelete(DeleteBehavior.Restrict);
        model.Entity<NguoiDungNhom>().HasOne<NhomNguoiDung>().WithMany()
            .HasForeignKey(x => x.MaNhom).OnDelete(DeleteBehavior.Restrict);

        model.Entity<PhieuThue>().HasIndex(x => x.MaDatPhong)
            .IsUnique().HasFilter("[MaDatPhong] IS NOT NULL");
        model.Entity<PhieuThue>().HasIndex(x => x.MaPhong)
            .IsUnique().HasFilter("[TinhTrang] = N'Đang thuê'");
        model.Entity<PhieuDatPhong>().HasIndex(x => new { x.MaPhong, x.NgayNhanDuKien, x.NgayTraDuKien });
        model.Entity<NguoiDung>().Property(x => x.NgayCapNhat).IsConcurrencyToken();

        model.Entity<LoaiPhong>().ToTable(t => t.HasCheckConstraint("CK_LoaiPhong",
            "DonGia > 0 AND TrangThai IN (N'Đang áp dụng', N'Ngừng áp dụng') AND ((DonGiaKeTiep IS NULL AND NgayDoiGia IS NULL) OR (DonGiaKeTiep IS NOT NULL AND NgayDoiGia IS NOT NULL AND DonGiaKeTiep > 0 AND NgayDoiGia > NgayApDungDonGia))"));
        model.Entity<Phong>().ToTable(t => t.HasCheckConstraint("CK_Phong",
            "TinhTrang IN (N'Trống', N'Đang thuê', N'Đã đặt', N'Đang dọn dẹp')"));
        model.Entity<LoaiKhach>().ToTable(t => t.HasCheckConstraint("CK_LoaiKhach",
            "HeSo > 0 AND TrangThai IN (N'Đang nhận', N'Ngừng nhận')"));
        model.Entity<PhieuDatPhong>().ToTable(t => t.HasCheckConstraint("CK_PhieuDatPhong",
            "SoKhachDuKien >= 1 AND NgayTraDuKien > NgayNhanDuKien AND TienDatCoc >= 0 AND TrangThai IN (N'Chưa nhận phòng', N'Đã nhận', N'Đã hủy')"));
        model.Entity<PhieuThue>().ToTable(t => t.HasCheckConstraint("CK_PhieuThue",
            "DonGiaPhong > 0 AND (NgayTraDuKien IS NULL OR NgayTraDuKien >= NgayBatDauThue) AND TinhTrang IN (N'Đang thuê', N'Đã thanh toán')"));
        model.Entity<DichVu>().ToTable(t => t.HasCheckConstraint("CK_DichVu",
            "DonGia > 0 AND TrangThai IN (N'Đang cung cấp', N'Ngừng cung cấp')"));
        model.Entity<SuDungDichVu>().ToTable(t => t.HasCheckConstraint("CK_SuDungDichVu",
            "SoLuong > 0 AND DonGiaSuDung > 0 AND ThanhTien = SoLuong * DonGiaSuDung"));
        model.Entity<HoaDon>().ToTable(t => t.HasCheckConstraint("CK_HoaDon",
            "TienPhong >= 0 AND TienDichVu >= 0 AND TienDatCoc >= 0 AND TriGia = TienPhong + TienDichVu - TienDatCoc"));
        model.Entity<ChiTietHoaDon>().ToTable(t => t.HasCheckConstraint("CK_ChiTietHoaDon",
            "SoNgayThue >= 1 AND DonGiaPhong > 0 AND TiLePhuThuApDung >= 0 AND HeSoKhachApDung > 0 AND DonGiaApDung > 0 AND ThanhTien = SoNgayThue * DonGiaApDung"));
        model.Entity<BaoCaoDoanhThu>().ToTable(t => t.HasCheckConstraint("CK_BaoCaoDoanhThu",
            "Thang BETWEEN 1 AND 12 AND Nam > 0 AND TongDoanhThu >= 0"));
        model.Entity<ChiTietBaoCaoDoanhThu>().ToTable(t => t.HasCheckConstraint("CK_ChiTietBaoCaoDoanhThu",
            "DoanhThu >= 0 AND TiLe BETWEEN 0 AND 100"));
        model.Entity<NguoiDung>().ToTable(t => t.HasCheckConstraint("CK_NguoiDung",
            "TrangThai IN (N'Đang hoạt động', N'Tạm khóa')"));
        model.Entity<PhuThu>().ToTable(t => t.HasCheckConstraint("CK_PhuThu",
            "KhachThu >= 2 AND TiLePhuThu BETWEEN 0 AND 1"));
        model.Entity<ThamSo>().ToTable(t => t.HasCheckConstraint("CK_ThamSo",
            "TenThamSo <> 'SoKhachToiDa' OR (GiaTri >= 1 AND GiaTri = FLOOR(GiaTri))"));

        ReferenceData.Seed(model);
    }
}
