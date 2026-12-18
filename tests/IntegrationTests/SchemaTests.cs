using HotelManagementApp.DAL;
using HotelManagementApp.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace IntegrationTests;

public class SchemaTests
{
    [Fact]
    public void InitialMigrationMatchesReportAndModel()
    {
        using var db = new HotelDbContext(new DbContextOptionsBuilder<HotelDbContext>()
            .UseSqlServer("Server=localhost;Database=HotelSchemaCheck;Trusted_Connection=True").Options);
        Assert.Contains(db.Database.GetMigrations(), name => name.EndsWith("_StayCancellation"));
        Assert.False(db.Database.HasPendingModelChanges());
        var tables = db.Model.GetEntityTypes().ToArray();
        Assert.Equal(21, tables.Length);
        Assert.Equal(21, tables.Sum(t => t.GetForeignKeys().Count()));
        Assert.All(tables.SelectMany(t => t.GetForeignKeys()), fk => Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior));
        var surcharge = db.Model.FindEntityType(typeof(PhuThu))!;
        Assert.Equal(new[] { "KhachThu", "NgayApDung" }, surcharge.FindPrimaryKey()!.Properties.Select(p => p.Name));
        var stays = db.Model.FindEntityType(typeof(PhieuThue))!;
        Assert.Contains(stays.GetIndexes(), i => i.IsUnique && i.GetFilter() == "[TinhTrang] = N'Đang thuê'");
    }
}
