using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelManagementApp.DAL.Migrations
{
    /// <inheritdoc />
    public partial class StayCancellation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BanSaoPhieuThue",
                table: "NHATKY",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.InsertData(
                table: "CHUCNANG",
                columns: new[] { "MaChucNang", "TenChucNang", "TenManHinhDuocLoad" },
                values: new object[] { 15, "Hủy phiếu thuê lập nhầm", "cancel_stay" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM [BANGPHANQUYEN] WHERE [MaChucNang] = 15");
            migrationBuilder.DeleteData(
                table: "CHUCNANG",
                keyColumn: "MaChucNang",
                keyValue: 15);

            migrationBuilder.DropColumn(
                name: "BanSaoPhieuThue",
                table: "NHATKY");
        }
    }
}
