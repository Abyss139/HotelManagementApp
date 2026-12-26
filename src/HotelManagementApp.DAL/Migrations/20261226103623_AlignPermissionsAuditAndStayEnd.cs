using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelManagementApp.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AlignPermissionsAuditAndStayEnd : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_PhieuThue",
                table: "PHIEUTHUE");

            migrationBuilder.Sql("""
                DELETE FROM [BANGPHANQUYEN] WHERE [MaChucNang] = 14;
                DELETE FROM [BANGPHANQUYEN] WHERE [MaChucNang] = 9 AND [MaNhom] = 2;
                DELETE FROM [CHUCNANG] WHERE [MaChucNang] = 14;

                IF NOT EXISTS (SELECT 1 FROM [BANGPHANQUYEN] WHERE [MaChucNang] = 5 AND [MaNhom] = 2)
                    INSERT INTO [BANGPHANQUYEN] ([MaChucNang], [MaNhom]) VALUES (5, 2);
                IF NOT EXISTS (SELECT 1 FROM [BANGPHANQUYEN] WHERE [MaChucNang] = 9 AND [MaNhom] = 3)
                    INSERT INTO [BANGPHANQUYEN] ([MaChucNang], [MaNhom]) VALUES (9, 3);
                IF NOT EXISTS (SELECT 1 FROM [BANGPHANQUYEN] WHERE [MaChucNang] = 15 AND [MaNhom] = 3)
                    INSERT INTO [BANGPHANQUYEN] ([MaChucNang], [MaNhom]) VALUES (15, 3);
                """);

            migrationBuilder.AddCheckConstraint(
                name: "CK_PhieuThue",
                table: "PHIEUTHUE",
                sql: "DonGiaPhong > 0 AND (NgayTraDuKien IS NULL OR NgayTraDuKien > NgayBatDauThue) AND TinhTrang IN (N'Đang thuê', N'Đã thanh toán')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_PhieuThue",
                table: "PHIEUTHUE");

            migrationBuilder.DeleteData(
                table: "BANGPHANQUYEN",
                keyColumns: new[] { "MaChucNang", "MaNhom" },
                keyValues: new object[] { 5, 2 });

            migrationBuilder.DeleteData(
                table: "BANGPHANQUYEN",
                keyColumns: new[] { "MaChucNang", "MaNhom" },
                keyValues: new object[] { 9, 3 });

            migrationBuilder.DeleteData(
                table: "BANGPHANQUYEN",
                keyColumns: new[] { "MaChucNang", "MaNhom" },
                keyValues: new object[] { 15, 3 });

            migrationBuilder.InsertData(
                table: "BANGPHANQUYEN",
                columns: new[] { "MaChucNang", "MaNhom" },
                values: new object[] { 9, 2 });

            migrationBuilder.InsertData(
                table: "CHUCNANG",
                columns: new[] { "MaChucNang", "TenChucNang", "TenManHinhDuocLoad" },
                values: new object[] { 14, "Phục hồi dữ liệu", "restore" });

            migrationBuilder.InsertData(
                table: "BANGPHANQUYEN",
                columns: new[] { "MaChucNang", "MaNhom" },
                values: new object[] { 14, 1 });

            migrationBuilder.AddCheckConstraint(
                name: "CK_PhieuThue",
                table: "PHIEUTHUE",
                sql: "DonGiaPhong > 0 AND (NgayTraDuKien IS NULL OR NgayTraDuKien >= NgayBatDauThue) AND TinhTrang IN (N'Đang thuê', N'Đã thanh toán')");
        }
    }
}
