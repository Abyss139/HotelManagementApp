using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelManagementApp.DAL.Migrations
{
    /// <inheritdoc />
    public partial class LimitSurchargeRate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_PhuThu",
                table: "PHUTHU");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PhuThu",
                table: "PHUTHU",
                sql: "KhachThu >= 2 AND TiLePhuThu BETWEEN 0 AND 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_PhuThu",
                table: "PHUTHU");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PhuThu",
                table: "PHUTHU",
                sql: "KhachThu >= 2 AND TiLePhuThu >= 0");
        }
    }
}
