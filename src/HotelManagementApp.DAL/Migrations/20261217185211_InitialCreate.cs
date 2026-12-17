using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace HotelManagementApp.DAL.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BAOCAODOANHTHU",
                columns: table => new
                {
                    MaBaoCao = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Thang = table.Column<int>(type: "int", nullable: false),
                    Nam = table.Column<int>(type: "int", nullable: false),
                    TongDoanhThu = table.Column<decimal>(type: "decimal(18,0)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BAOCAODOANHTHU", x => x.MaBaoCao);
                    table.CheckConstraint("CK_BaoCaoDoanhThu", "Thang BETWEEN 1 AND 12 AND Nam > 0 AND TongDoanhThu >= 0");
                });

            migrationBuilder.CreateTable(
                name: "CHUCNANG",
                columns: table => new
                {
                    MaChucNang = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenChucNang = table.Column<string>(type: "nvarchar(100)", nullable: false),
                    TenManHinhDuocLoad = table.Column<string>(type: "varchar(100)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CHUCNANG", x => x.MaChucNang);
                });

            migrationBuilder.CreateTable(
                name: "DICHVU",
                columns: table => new
                {
                    MaDichVu = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenDichVu = table.Column<string>(type: "nvarchar(100)", nullable: false),
                    DonViTinh = table.Column<string>(type: "nvarchar(20)", nullable: false),
                    DonGia = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    TrangThai = table.Column<string>(type: "nvarchar(20)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DICHVU", x => x.MaDichVu);
                    table.CheckConstraint("CK_DichVu", "DonGia > 0 AND TrangThai IN (N'Đang cung cấp', N'Ngừng cung cấp')");
                });

            migrationBuilder.CreateTable(
                name: "LOAIKHACH",
                columns: table => new
                {
                    MaLoaiKhach = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenLoaiKhach = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    HeSo = table.Column<decimal>(type: "decimal(4,2)", nullable: false),
                    TrangThai = table.Column<string>(type: "nvarchar(20)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LOAIKHACH", x => x.MaLoaiKhach);
                    table.CheckConstraint("CK_LoaiKhach", "HeSo > 0 AND TrangThai IN (N'Đang nhận', N'Ngừng nhận')");
                });

            migrationBuilder.CreateTable(
                name: "LOAIPHONG",
                columns: table => new
                {
                    MaLoaiPhong = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenLoaiPhong = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    DonGia = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    TrangThai = table.Column<string>(type: "nvarchar(20)", nullable: false),
                    NgayApDungDonGia = table.Column<DateOnly>(type: "date", nullable: false),
                    DonGiaKeTiep = table.Column<decimal>(type: "decimal(18,0)", nullable: true),
                    NgayDoiGia = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LOAIPHONG", x => x.MaLoaiPhong);
                    table.CheckConstraint("CK_LoaiPhong", "DonGia > 0 AND TrangThai IN (N'Đang áp dụng', N'Ngừng áp dụng') AND ((DonGiaKeTiep IS NULL AND NgayDoiGia IS NULL) OR (DonGiaKeTiep IS NOT NULL AND NgayDoiGia IS NOT NULL AND DonGiaKeTiep > 0 AND NgayDoiGia > NgayApDungDonGia))");
                });

            migrationBuilder.CreateTable(
                name: "NGUOIDUNG",
                columns: table => new
                {
                    TenDangNhap = table.Column<string>(type: "varchar(50)", nullable: false),
                    MatKhau = table.Column<string>(type: "varchar(255)", nullable: false),
                    HoTen = table.Column<string>(type: "nvarchar(100)", nullable: false),
                    SoDienThoai = table.Column<string>(type: "varchar(15)", nullable: true),
                    TrangThai = table.Column<string>(type: "nvarchar(20)", nullable: false),
                    YeuCauDoiMatKhau = table.Column<bool>(type: "bit", nullable: false),
                    NgayTao = table.Column<DateTime>(type: "datetime", nullable: false),
                    NgayCapNhat = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NGUOIDUNG", x => x.TenDangNhap);
                    table.CheckConstraint("CK_NguoiDung", "TrangThai IN (N'Đang hoạt động', N'Tạm khóa')");
                });

            migrationBuilder.CreateTable(
                name: "NHOMNGUOIDUNG",
                columns: table => new
                {
                    MaNhom = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenNhom = table.Column<string>(type: "nvarchar(50)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NHOMNGUOIDUNG", x => x.MaNhom);
                });

            migrationBuilder.CreateTable(
                name: "PHUTHU",
                columns: table => new
                {
                    KhachThu = table.Column<int>(type: "int", nullable: false),
                    NgayApDung = table.Column<DateOnly>(type: "date", nullable: false),
                    TiLePhuThu = table.Column<decimal>(type: "decimal(4,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PHUTHU", x => new { x.KhachThu, x.NgayApDung });
                    table.CheckConstraint("CK_PhuThu", "KhachThu >= 2 AND TiLePhuThu >= 0");
                });

            migrationBuilder.CreateTable(
                name: "THAMSO",
                columns: table => new
                {
                    TenThamSo = table.Column<string>(type: "varchar(50)", nullable: false),
                    GiaTri = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_THAMSO", x => x.TenThamSo);
                    table.CheckConstraint("CK_ThamSo", "TenThamSo <> 'SoKhachToiDa' OR (GiaTri >= 1 AND GiaTri = FLOOR(GiaTri))");
                });

            migrationBuilder.CreateTable(
                name: "CT_KHACHHANG",
                columns: table => new
                {
                    MaKhachHang = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    HoTen = table.Column<string>(type: "nvarchar(100)", nullable: false),
                    MaLoaiKhach = table.Column<int>(type: "int", nullable: false),
                    CCCD = table.Column<string>(type: "varchar(20)", nullable: false),
                    DiaChi = table.Column<string>(type: "nvarchar(255)", nullable: true),
                    SoDienThoai = table.Column<string>(type: "varchar(15)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CT_KHACHHANG", x => x.MaKhachHang);
                    table.ForeignKey(
                        name: "FK_CT_KHACHHANG_LOAIKHACH_MaLoaiKhach",
                        column: x => x.MaLoaiKhach,
                        principalTable: "LOAIKHACH",
                        principalColumn: "MaLoaiKhach",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CT_BAOCAODOANHTHU",
                columns: table => new
                {
                    MaBaoCao = table.Column<int>(type: "int", nullable: false),
                    MaLoaiPhong = table.Column<int>(type: "int", nullable: false),
                    DoanhThu = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    TiLe = table.Column<decimal>(type: "decimal(5,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CT_BAOCAODOANHTHU", x => new { x.MaBaoCao, x.MaLoaiPhong });
                    table.CheckConstraint("CK_ChiTietBaoCaoDoanhThu", "DoanhThu >= 0 AND TiLe BETWEEN 0 AND 100");
                    table.ForeignKey(
                        name: "FK_CT_BAOCAODOANHTHU_BAOCAODOANHTHU_MaBaoCao",
                        column: x => x.MaBaoCao,
                        principalTable: "BAOCAODOANHTHU",
                        principalColumn: "MaBaoCao",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CT_BAOCAODOANHTHU_LOAIPHONG_MaLoaiPhong",
                        column: x => x.MaLoaiPhong,
                        principalTable: "LOAIPHONG",
                        principalColumn: "MaLoaiPhong",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PHONG",
                columns: table => new
                {
                    MaPhong = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenPhong = table.Column<string>(type: "nvarchar(20)", nullable: false),
                    MaLoaiPhong = table.Column<int>(type: "int", nullable: false),
                    GhiChu = table.Column<string>(type: "nvarchar(255)", nullable: true),
                    TinhTrang = table.Column<string>(type: "nvarchar(20)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PHONG", x => x.MaPhong);
                    table.CheckConstraint("CK_Phong", "TinhTrang IN (N'Trống', N'Đang thuê', N'Đã đặt', N'Đang dọn dẹp')");
                    table.ForeignKey(
                        name: "FK_PHONG_LOAIPHONG_MaLoaiPhong",
                        column: x => x.MaLoaiPhong,
                        principalTable: "LOAIPHONG",
                        principalColumn: "MaLoaiPhong",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HOADON",
                columns: table => new
                {
                    MaHoaDon = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NgayThanhToan = table.Column<DateTime>(type: "datetime", nullable: false),
                    TenKhachHangCoQuan = table.Column<string>(type: "nvarchar(150)", nullable: false),
                    DiaChi = table.Column<string>(type: "nvarchar(255)", nullable: true),
                    TienPhong = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    TienDichVu = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    TienDatCoc = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    TriGia = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    TenDangNhap = table.Column<string>(type: "varchar(50)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HOADON", x => x.MaHoaDon);
                    table.CheckConstraint("CK_HoaDon", "TienPhong >= 0 AND TienDichVu >= 0 AND TienDatCoc >= 0 AND TriGia = TienPhong + TienDichVu - TienDatCoc");
                    table.ForeignKey(
                        name: "FK_HOADON_NGUOIDUNG_TenDangNhap",
                        column: x => x.TenDangNhap,
                        principalTable: "NGUOIDUNG",
                        principalColumn: "TenDangNhap",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "NHATKY",
                columns: table => new
                {
                    MaNhatKy = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenDangNhap = table.Column<string>(type: "varchar(50)", nullable: false),
                    ThaoTac = table.Column<string>(type: "nvarchar(100)", nullable: false),
                    DoiTuong = table.Column<string>(type: "nvarchar(100)", nullable: false),
                    ThoiGian = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NHATKY", x => x.MaNhatKy);
                    table.ForeignKey(
                        name: "FK_NHATKY_NGUOIDUNG_TenDangNhap",
                        column: x => x.TenDangNhap,
                        principalTable: "NGUOIDUNG",
                        principalColumn: "TenDangNhap",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BANGPHANQUYEN",
                columns: table => new
                {
                    MaNhom = table.Column<int>(type: "int", nullable: false),
                    MaChucNang = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BANGPHANQUYEN", x => new { x.MaNhom, x.MaChucNang });
                    table.ForeignKey(
                        name: "FK_BANGPHANQUYEN_CHUCNANG_MaChucNang",
                        column: x => x.MaChucNang,
                        principalTable: "CHUCNANG",
                        principalColumn: "MaChucNang",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BANGPHANQUYEN_NHOMNGUOIDUNG_MaNhom",
                        column: x => x.MaNhom,
                        principalTable: "NHOMNGUOIDUNG",
                        principalColumn: "MaNhom",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "NGUOIDUNG_NHOM",
                columns: table => new
                {
                    TenDangNhap = table.Column<string>(type: "varchar(50)", nullable: false),
                    MaNhom = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NGUOIDUNG_NHOM", x => new { x.TenDangNhap, x.MaNhom });
                    table.ForeignKey(
                        name: "FK_NGUOIDUNG_NHOM_NGUOIDUNG_TenDangNhap",
                        column: x => x.TenDangNhap,
                        principalTable: "NGUOIDUNG",
                        principalColumn: "TenDangNhap",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NGUOIDUNG_NHOM_NHOMNGUOIDUNG_MaNhom",
                        column: x => x.MaNhom,
                        principalTable: "NHOMNGUOIDUNG",
                        principalColumn: "MaNhom",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PHIEUDATPHONG",
                columns: table => new
                {
                    MaDatPhong = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaKhachHang = table.Column<int>(type: "int", nullable: false),
                    MaPhong = table.Column<int>(type: "int", nullable: false),
                    SoKhachDuKien = table.Column<int>(type: "int", nullable: false),
                    NgayNhanDuKien = table.Column<DateOnly>(type: "date", nullable: false),
                    NgayTraDuKien = table.Column<DateOnly>(type: "date", nullable: false),
                    NgayLap = table.Column<DateTime>(type: "datetime", nullable: false),
                    TienDatCoc = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    GhiChu = table.Column<string>(type: "nvarchar(255)", nullable: true),
                    TrangThai = table.Column<string>(type: "nvarchar(20)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PHIEUDATPHONG", x => x.MaDatPhong);
                    table.CheckConstraint("CK_PhieuDatPhong", "SoKhachDuKien >= 1 AND NgayTraDuKien > NgayNhanDuKien AND TienDatCoc >= 0 AND TrangThai IN (N'Chưa nhận phòng', N'Đã nhận', N'Đã hủy')");
                    table.ForeignKey(
                        name: "FK_PHIEUDATPHONG_CT_KHACHHANG_MaKhachHang",
                        column: x => x.MaKhachHang,
                        principalTable: "CT_KHACHHANG",
                        principalColumn: "MaKhachHang",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PHIEUDATPHONG_PHONG_MaPhong",
                        column: x => x.MaPhong,
                        principalTable: "PHONG",
                        principalColumn: "MaPhong",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PHIEUTHUE",
                columns: table => new
                {
                    MaPhieuThue = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaPhong = table.Column<int>(type: "int", nullable: false),
                    NgayBatDauThue = table.Column<DateOnly>(type: "date", nullable: false),
                    MaDatPhong = table.Column<int>(type: "int", nullable: true),
                    TinhTrang = table.Column<string>(type: "nvarchar(20)", nullable: false),
                    DonGiaPhong = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    NgayTraDuKien = table.Column<DateOnly>(type: "date", nullable: true),
                    MaLoaiPhong = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PHIEUTHUE", x => x.MaPhieuThue);
                    table.CheckConstraint("CK_PhieuThue", "DonGiaPhong > 0 AND (NgayTraDuKien IS NULL OR NgayTraDuKien >= NgayBatDauThue) AND TinhTrang IN (N'Đang thuê', N'Đã thanh toán')");
                    table.ForeignKey(
                        name: "FK_PHIEUTHUE_LOAIPHONG_MaLoaiPhong",
                        column: x => x.MaLoaiPhong,
                        principalTable: "LOAIPHONG",
                        principalColumn: "MaLoaiPhong",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PHIEUTHUE_PHIEUDATPHONG_MaDatPhong",
                        column: x => x.MaDatPhong,
                        principalTable: "PHIEUDATPHONG",
                        principalColumn: "MaDatPhong",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PHIEUTHUE_PHONG_MaPhong",
                        column: x => x.MaPhong,
                        principalTable: "PHONG",
                        principalColumn: "MaPhong",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CT_HOADON",
                columns: table => new
                {
                    MaHoaDon = table.Column<int>(type: "int", nullable: false),
                    MaPhieuThue = table.Column<int>(type: "int", nullable: false),
                    SoNgayThue = table.Column<int>(type: "int", nullable: false),
                    DonGiaPhong = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TiLePhuThuApDung = table.Column<decimal>(type: "decimal(4,2)", nullable: false),
                    HeSoKhachApDung = table.Column<decimal>(type: "decimal(4,2)", nullable: false),
                    DonGiaApDung = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    ThanhTien = table.Column<decimal>(type: "decimal(18,0)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CT_HOADON", x => new { x.MaHoaDon, x.MaPhieuThue });
                    table.CheckConstraint("CK_ChiTietHoaDon", "SoNgayThue >= 1 AND DonGiaPhong > 0 AND TiLePhuThuApDung >= 0 AND HeSoKhachApDung > 0 AND DonGiaApDung > 0 AND ThanhTien = SoNgayThue * DonGiaApDung");
                    table.ForeignKey(
                        name: "FK_CT_HOADON_HOADON_MaHoaDon",
                        column: x => x.MaHoaDon,
                        principalTable: "HOADON",
                        principalColumn: "MaHoaDon",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CT_HOADON_PHIEUTHUE_MaPhieuThue",
                        column: x => x.MaPhieuThue,
                        principalTable: "PHIEUTHUE",
                        principalColumn: "MaPhieuThue",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CT_PHIEUTHUE",
                columns: table => new
                {
                    MaPhieuThue = table.Column<int>(type: "int", nullable: false),
                    MaKhachHang = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CT_PHIEUTHUE", x => new { x.MaPhieuThue, x.MaKhachHang });
                    table.ForeignKey(
                        name: "FK_CT_PHIEUTHUE_CT_KHACHHANG_MaKhachHang",
                        column: x => x.MaKhachHang,
                        principalTable: "CT_KHACHHANG",
                        principalColumn: "MaKhachHang",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CT_PHIEUTHUE_PHIEUTHUE_MaPhieuThue",
                        column: x => x.MaPhieuThue,
                        principalTable: "PHIEUTHUE",
                        principalColumn: "MaPhieuThue",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CT_SUDUNGDICHVU",
                columns: table => new
                {
                    MaSuDung = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaPhieuThue = table.Column<int>(type: "int", nullable: false),
                    MaDichVu = table.Column<int>(type: "int", nullable: false),
                    NgaySuDung = table.Column<DateTime>(type: "datetime", nullable: false),
                    SoLuong = table.Column<int>(type: "int", nullable: false),
                    DonGiaSuDung = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    ThanhTien = table.Column<decimal>(type: "decimal(18,0)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CT_SUDUNGDICHVU", x => x.MaSuDung);
                    table.CheckConstraint("CK_SuDungDichVu", "SoLuong > 0 AND DonGiaSuDung > 0 AND ThanhTien = SoLuong * DonGiaSuDung");
                    table.ForeignKey(
                        name: "FK_CT_SUDUNGDICHVU_DICHVU_MaDichVu",
                        column: x => x.MaDichVu,
                        principalTable: "DICHVU",
                        principalColumn: "MaDichVu",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CT_SUDUNGDICHVU_PHIEUTHUE_MaPhieuThue",
                        column: x => x.MaPhieuThue,
                        principalTable: "PHIEUTHUE",
                        principalColumn: "MaPhieuThue",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "CHUCNANG",
                columns: new[] { "MaChucNang", "TenChucNang", "TenManHinhDuocLoad" },
                values: new object[,]
                {
                    { 1, "Tra cứu phòng", "rooms" },
                    { 2, "Lập danh mục phòng", "catalog" },
                    { 3, "Lập phiếu thuê", "stays" },
                    { 4, "Lập hóa đơn", "invoices" },
                    { 5, "Lập báo cáo tháng", "reports" },
                    { 6, "Thay đổi quy định", "rules" },
                    { 7, "Đặt phòng", "bookings" },
                    { 8, "Quản lý khách hàng", "guests" },
                    { 9, "Quản lý danh mục dịch vụ", "services" },
                    { 10, "Ghi nhận dịch vụ", "usage" },
                    { 11, "Quản lý tài khoản và phân quyền", "access" },
                    { 12, "Nhập Excel", "import" },
                    { 13, "Xem nhật ký", "audit" },
                    { 14, "Phục hồi dữ liệu", "restore" }
                });

            migrationBuilder.InsertData(
                table: "LOAIKHACH",
                columns: new[] { "MaLoaiKhach", "HeSo", "TenLoaiKhach", "TrangThai" },
                values: new object[,]
                {
                    { 1, 1m, "Nội địa", "Đang nhận" },
                    { 2, 1.5m, "Nước ngoài", "Đang nhận" }
                });

            migrationBuilder.InsertData(
                table: "LOAIPHONG",
                columns: new[] { "MaLoaiPhong", "DonGia", "DonGiaKeTiep", "NgayApDungDonGia", "NgayDoiGia", "TenLoaiPhong", "TrangThai" },
                values: new object[,]
                {
                    { 1, 150000m, null, new DateOnly(2000, 1, 1), null, "A", "Đang áp dụng" },
                    { 2, 170000m, null, new DateOnly(2000, 1, 1), null, "B", "Đang áp dụng" },
                    { 3, 200000m, null, new DateOnly(2000, 1, 1), null, "C", "Đang áp dụng" }
                });

            migrationBuilder.InsertData(
                table: "NHOMNGUOIDUNG",
                columns: new[] { "MaNhom", "TenNhom" },
                values: new object[,]
                {
                    { 1, "Quản trị hệ thống" },
                    { 2, "Ban giám đốc" },
                    { 3, "Ban quản lý (lễ tân)" },
                    { 4, "Khác" }
                });

            migrationBuilder.InsertData(
                table: "PHUTHU",
                columns: new[] { "KhachThu", "NgayApDung", "TiLePhuThu" },
                values: new object[] { 3, new DateOnly(2000, 1, 1), 0.25m });

            migrationBuilder.InsertData(
                table: "THAMSO",
                columns: new[] { "TenThamSo", "GiaTri" },
                values: new object[] { "SoKhachToiDa", 3m });

            migrationBuilder.InsertData(
                table: "BANGPHANQUYEN",
                columns: new[] { "MaChucNang", "MaNhom" },
                values: new object[,]
                {
                    { 1, 1 },
                    { 6, 1 },
                    { 9, 1 },
                    { 11, 1 },
                    { 13, 1 },
                    { 14, 1 },
                    { 1, 2 },
                    { 2, 2 },
                    { 6, 2 },
                    { 9, 2 },
                    { 1, 3 },
                    { 3, 3 },
                    { 4, 3 },
                    { 5, 3 },
                    { 7, 3 },
                    { 8, 3 },
                    { 10, 3 },
                    { 12, 3 },
                    { 1, 4 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_BANGPHANQUYEN_MaChucNang",
                table: "BANGPHANQUYEN",
                column: "MaChucNang");

            migrationBuilder.CreateIndex(
                name: "IX_BAOCAODOANHTHU_Thang_Nam",
                table: "BAOCAODOANHTHU",
                columns: new[] { "Thang", "Nam" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CHUCNANG_TenManHinhDuocLoad",
                table: "CHUCNANG",
                column: "TenManHinhDuocLoad",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CT_BAOCAODOANHTHU_MaLoaiPhong",
                table: "CT_BAOCAODOANHTHU",
                column: "MaLoaiPhong");

            migrationBuilder.CreateIndex(
                name: "IX_CT_HOADON_MaPhieuThue",
                table: "CT_HOADON",
                column: "MaPhieuThue",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CT_KHACHHANG_CCCD",
                table: "CT_KHACHHANG",
                column: "CCCD",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CT_KHACHHANG_MaLoaiKhach",
                table: "CT_KHACHHANG",
                column: "MaLoaiKhach");

            migrationBuilder.CreateIndex(
                name: "IX_CT_PHIEUTHUE_MaKhachHang",
                table: "CT_PHIEUTHUE",
                column: "MaKhachHang");

            migrationBuilder.CreateIndex(
                name: "IX_CT_SUDUNGDICHVU_MaDichVu",
                table: "CT_SUDUNGDICHVU",
                column: "MaDichVu");

            migrationBuilder.CreateIndex(
                name: "IX_CT_SUDUNGDICHVU_MaPhieuThue",
                table: "CT_SUDUNGDICHVU",
                column: "MaPhieuThue");

            migrationBuilder.CreateIndex(
                name: "IX_DICHVU_TenDichVu",
                table: "DICHVU",
                column: "TenDichVu",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HOADON_TenDangNhap",
                table: "HOADON",
                column: "TenDangNhap");

            migrationBuilder.CreateIndex(
                name: "IX_LOAIKHACH_TenLoaiKhach",
                table: "LOAIKHACH",
                column: "TenLoaiKhach",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LOAIPHONG_TenLoaiPhong",
                table: "LOAIPHONG",
                column: "TenLoaiPhong",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NGUOIDUNG_NHOM_MaNhom",
                table: "NGUOIDUNG_NHOM",
                column: "MaNhom");

            migrationBuilder.CreateIndex(
                name: "IX_NHATKY_TenDangNhap",
                table: "NHATKY",
                column: "TenDangNhap");

            migrationBuilder.CreateIndex(
                name: "IX_NHOMNGUOIDUNG_TenNhom",
                table: "NHOMNGUOIDUNG",
                column: "TenNhom",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PHIEUDATPHONG_MaKhachHang",
                table: "PHIEUDATPHONG",
                column: "MaKhachHang");

            migrationBuilder.CreateIndex(
                name: "IX_PHIEUDATPHONG_MaPhong_NgayNhanDuKien_NgayTraDuKien",
                table: "PHIEUDATPHONG",
                columns: new[] { "MaPhong", "NgayNhanDuKien", "NgayTraDuKien" });

            migrationBuilder.CreateIndex(
                name: "IX_PHIEUTHUE_MaDatPhong",
                table: "PHIEUTHUE",
                column: "MaDatPhong",
                unique: true,
                filter: "[MaDatPhong] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PHIEUTHUE_MaLoaiPhong",
                table: "PHIEUTHUE",
                column: "MaLoaiPhong");

            migrationBuilder.CreateIndex(
                name: "IX_PHIEUTHUE_MaPhong",
                table: "PHIEUTHUE",
                column: "MaPhong",
                unique: true,
                filter: "[TinhTrang] = N'Đang thuê'");

            migrationBuilder.CreateIndex(
                name: "IX_PHONG_MaLoaiPhong",
                table: "PHONG",
                column: "MaLoaiPhong");

            migrationBuilder.CreateIndex(
                name: "IX_PHONG_TenPhong",
                table: "PHONG",
                column: "TenPhong",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BANGPHANQUYEN");

            migrationBuilder.DropTable(
                name: "CT_BAOCAODOANHTHU");

            migrationBuilder.DropTable(
                name: "CT_HOADON");

            migrationBuilder.DropTable(
                name: "CT_PHIEUTHUE");

            migrationBuilder.DropTable(
                name: "CT_SUDUNGDICHVU");

            migrationBuilder.DropTable(
                name: "NGUOIDUNG_NHOM");

            migrationBuilder.DropTable(
                name: "NHATKY");

            migrationBuilder.DropTable(
                name: "PHUTHU");

            migrationBuilder.DropTable(
                name: "THAMSO");

            migrationBuilder.DropTable(
                name: "CHUCNANG");

            migrationBuilder.DropTable(
                name: "BAOCAODOANHTHU");

            migrationBuilder.DropTable(
                name: "HOADON");

            migrationBuilder.DropTable(
                name: "DICHVU");

            migrationBuilder.DropTable(
                name: "PHIEUTHUE");

            migrationBuilder.DropTable(
                name: "NHOMNGUOIDUNG");

            migrationBuilder.DropTable(
                name: "NGUOIDUNG");

            migrationBuilder.DropTable(
                name: "PHIEUDATPHONG");

            migrationBuilder.DropTable(
                name: "CT_KHACHHANG");

            migrationBuilder.DropTable(
                name: "PHONG");

            migrationBuilder.DropTable(
                name: "LOAIKHACH");

            migrationBuilder.DropTable(
                name: "LOAIPHONG");
        }
    }
}
