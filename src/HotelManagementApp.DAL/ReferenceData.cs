using HotelManagementApp.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementApp.DAL;

internal static class ReferenceData
{
    public static void Seed(ModelBuilder model)
    {
        var start = new DateOnly(2000, 1, 1);
        model.Entity<LoaiPhong>().HasData(
            new LoaiPhong { MaLoaiPhong = 1, TenLoaiPhong = "A", DonGia = 150000, TrangThai = "Đang áp dụng", NgayApDungDonGia = start },
            new LoaiPhong { MaLoaiPhong = 2, TenLoaiPhong = "B", DonGia = 170000, TrangThai = "Đang áp dụng", NgayApDungDonGia = start },
            new LoaiPhong { MaLoaiPhong = 3, TenLoaiPhong = "C", DonGia = 200000, TrangThai = "Đang áp dụng", NgayApDungDonGia = start });
        model.Entity<LoaiKhach>().HasData(
            new LoaiKhach { MaLoaiKhach = 1, TenLoaiKhach = "Nội địa", HeSo = 1, TrangThai = "Đang nhận" },
            new LoaiKhach { MaLoaiKhach = 2, TenLoaiKhach = "Nước ngoài", HeSo = 1.5m, TrangThai = "Đang nhận" });
        model.Entity<PhuThu>().HasData(new PhuThu { KhachThu = 3, TiLePhuThu = 0.25m, NgayApDung = start });
        model.Entity<ThamSo>().HasData(new ThamSo { TenThamSo = "SoKhachToiDa", GiaTri = 3 });

        string[] groups = ["Quản trị hệ thống", "Ban giám đốc", "Ban quản lý (lễ tân)", "Khác"];
        model.Entity<NhomNguoiDung>().HasData(groups.Select((name, i) =>
            new NhomNguoiDung { MaNhom = i + 1, TenNhom = name }));

        (int Id, string Code, string Name, int[] Roles)[] permissions =
        [
            (1, "rooms", "Tra cứu phòng", [1, 2, 3, 4]),
            (2, "catalog", "Lập danh mục phòng", [2]),
            (3, "stays", "Lập phiếu thuê", [3]),
            (4, "invoices", "Lập hóa đơn", [3]),
            (5, "reports", "Lập báo cáo tháng", [3]),
            (6, "rules", "Thay đổi quy định", [1, 2]),
            (7, "bookings", "Đặt phòng", [3]),
            (8, "guests", "Quản lý khách hàng", [3]),
            (9, "services", "Quản lý danh mục dịch vụ", [1, 2]),
            (10, "usage", "Ghi nhận dịch vụ", [3]),
            (11, "access", "Quản lý tài khoản và phân quyền", [1]),
            (12, "import", "Nhập Excel", [3]),
            (13, "audit", "Xem nhật ký", [1]),
            (14, "restore", "Phục hồi dữ liệu", [1]),
            (15, "cancel_stay", "Hủy phiếu thuê lập nhầm", [])
        ];
        model.Entity<ChucNang>().HasData(permissions.Select(p =>
            new ChucNang { MaChucNang = p.Id, TenChucNang = p.Name, TenManHinhDuocLoad = p.Code }));
        model.Entity<BangPhanQuyen>().HasData(permissions.SelectMany(p => p.Roles.Select(role =>
            new BangPhanQuyen { MaChucNang = p.Id, MaNhom = role })));
    }
}
