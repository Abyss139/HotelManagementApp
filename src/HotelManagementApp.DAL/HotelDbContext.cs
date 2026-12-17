using Microsoft.EntityFrameworkCore;

namespace HotelManagementApp.DAL;

public sealed class HotelDbContext(DbContextOptions<HotelDbContext> options) : DbContext(options);
