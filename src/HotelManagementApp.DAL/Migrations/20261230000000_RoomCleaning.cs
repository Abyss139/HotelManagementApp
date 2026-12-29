using Microsoft.EntityFrameworkCore.Migrations;

namespace HotelManagementApp.DAL.Migrations;

public partial class RoomCleaning : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "CleaningStartedAt", table: "PHONG", type: "datetimeoffset", nullable: true);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropColumn(name: "CleaningStartedAt", table: "PHONG");
}
