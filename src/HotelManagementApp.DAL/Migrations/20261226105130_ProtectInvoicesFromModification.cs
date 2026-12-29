using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelManagementApp.DAL.Migrations
{
    /// <inheritdoc />
    public partial class ProtectInvoicesFromModification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE OR ALTER TRIGGER [dbo].[TR_HoaDon_Immutable]
                ON [dbo].[HOADON]
                INSTEAD OF UPDATE, DELETE
                AS
                BEGIN
                    THROW 50001, N'Không được phép sửa hoặc xóa hóa đơn thanh toán.', 1;
                END;
                """);

            migrationBuilder.Sql("""
                CREATE OR ALTER TRIGGER [dbo].[TR_ChiTietHoaDon_Immutable]
                ON [dbo].[CT_HOADON]
                INSTEAD OF UPDATE, DELETE
                AS
                BEGIN
                    THROW 50001, N'Không được phép sửa hoặc xóa chi tiết hóa đơn thanh toán.', 1;
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS [dbo].[TR_ChiTietHoaDon_Immutable];");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS [dbo].[TR_HoaDon_Immutable];");
        }
    }
}
