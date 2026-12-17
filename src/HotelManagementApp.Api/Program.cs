using HotelManagementApp.BUS;
using HotelManagementApp.DAL;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddSingleton<IRoomCatalog, DemoRoomCatalog>();
builder.Services.AddScoped<RoomSearch>();

var connection = builder.Configuration.GetConnectionString("DefaultConnection");
if (!string.IsNullOrWhiteSpace(connection))
{
    builder.Services.AddDbContext<HotelDbContext>(options => options.UseSqlServer(connection));
}

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();
app.MapGet("/api/health", async (IServiceProvider services, CancellationToken cancellationToken) =>
{
    var database = services.GetService<HotelDbContext>();
    if (database is not null && !await database.Database.CanConnectAsync(cancellationToken))
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);

    return Results.Ok(new { rooms = "demo", database = database is null ? "disabled" : "connected" });
});

app.Run();

public partial class Program { }
