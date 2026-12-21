using HotelManagementApp.Api;
using HotelManagementApp.BUS;
using HotelManagementApp.DAL;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddSingleton<IRoomCatalog, DemoRoomCatalog>();
builder.Services.AddScoped<RoomSearch>();

var connection = builder.Configuration.GetConnectionString("DefaultConnection");
var seedDemo = builder.Configuration.GetValue<bool>("Database:SeedDemoData");
var initialize = builder.Configuration.GetValue<bool>("Database:Initialize");
var demo = string.IsNullOrWhiteSpace(connection);
if (seedDemo && (demo || !initialize))
    throw new InvalidOperationException("Demo có dữ liệu cần kết nối SQL Server và Database__Initialize=true.");
if (!demo)
{
    var sql = new SqlConnectionStringBuilder(connection);
    var db = sql.InitialCatalog;
    if (new[] { "", "master", "tempdb", "model", "msdb" }.Contains(db.Trim(), StringComparer.OrdinalIgnoreCase))
        throw new InvalidOperationException("Cần cấu hình CSDL khách sạn riêng.");
    if (seedDemo)
        sql.InitialCatalog = DatabaseBootstrap.DemoCatalog(db);
    builder.Services.AddDbContext<HotelDbContext>(options => options.UseSqlServer(sql.ConnectionString));
    builder.Services.AddScoped<IAccessStore, AccessStore>();
    builder.Services.AddScoped<AccessService>();
    builder.Services.AddScoped<IRoomStore, RoomStore>();
    builder.Services.AddScoped<RoomService>();
    builder.Services.AddScoped<IGuestStore, GuestStore>();
    builder.Services.AddScoped<GuestService>();
    builder.Services.AddScoped<IFrontDeskStore, FrontDeskStore>();
    builder.Services.AddScoped<FrontDeskService>();
    builder.Services.AddScoped<IServiceStore, ServiceStore>();
    builder.Services.AddScoped<ServiceCatalogService>();
    builder.Services.AddScoped<IInvoiceStore, InvoiceStore>();
    builder.Services.AddScoped<InvoiceService>();
    builder.Services.AddScoped<IRulesStore, RulesStore>();
    builder.Services.AddScoped<RulesService>();
    builder.Services.AddScoped<IReportStore, ReportStore>();
    builder.Services.AddScoped<ReportService>();
    builder.Services.AddScoped<HotelSession>();
    builder.Services.AddMemoryCache();
    builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
        .AddCookie(o =>
        {
            o.EventsType = typeof(HotelSession);
            o.Cookie.Name = "HotelDesk";
            o.Cookie.SameSite = SameSiteMode.Strict;
            o.Cookie.HttpOnly = true;
            o.ExpireTimeSpan = TimeSpan.FromHours(8);
            o.SlidingExpiration = false;
        });
    builder.Services.AddAuthorization(o =>
    {
        foreach (var code in new[] { "rooms", "catalog", "stays", "bookings", "guests", "import", "services", "usage", "invoices", "rules", "reports", "access", "audit" })
            o.AddPolicy(code, p => p.RequireClaim("permission", code));
        o.AddPolicy("cancel_stay", p => p.RequireClaim("permission", "cancel_stay"));
        o.AddPolicy("services_read", p => p.RequireAssertion(ctx =>
            ctx.User.HasClaim("permission", "services") || ctx.User.HasClaim("permission", "usage")));
    });
    builder.Services.AddRateLimiter(o =>
    {
        o.RejectionStatusCode = 429;
        o.AddFixedWindowLimiter("login", l => { l.PermitLimit = 30; l.Window = TimeSpan.FromMinutes(1); });
    });
}
else
{
    builder.Services.AddAuthentication();
    builder.Services.AddAuthorization(o => o.AddPolicy("rooms", p => p.RequireAssertion(_ => true)));
}

var app = builder.Build();
if (app.Environment.IsDevelopment()) app.MapOpenApi();

app.Use(async (ctx, next) =>
{
    var path = ctx.Request.Path;
    ctx.Response.Headers.CacheControl = "no-store";
    if (demo && (path.StartsWithSegments("/api/session")
        || path.StartsWithSegments("/api/access")
        || path.StartsWithSegments("/api/guests")
        || path.StartsWithSegments("/api/reservations")
        || path.StartsWithSegments("/api/stays")
        || path.StartsWithSegments("/api/services")
        || path.StartsWithSegments("/api/invoices")
        || path.StartsWithSegments("/api/rules")
        || path.StartsWithSegments("/api/revenue-reports")
        || path.StartsWithSegments("/api/rooms/batch")
        || path.StartsWithSegments("/api/rooms/types")))
    {
        ctx.Response.StatusCode = 404;
        return;
    }
    if (!HttpMethods.IsGet(ctx.Request.Method) && !HttpMethods.IsHead(ctx.Request.Method)
        && ctx.Request.Headers["X-Hotel-Request"] != "1")
    {
        ctx.Response.StatusCode = 400;
        return;
    }
    try { await next(); }
    catch (AccessError ex)
    {
        ctx.Response.StatusCode = 400;
        await ctx.Response.WriteAsJsonAsync(new { message = ex.Message });
    }
    catch (NoChanges)
    {
        ctx.Response.StatusCode = StatusCodes.Status204NoContent;
    }
    catch (ValidationError ex)
    {
        ctx.Response.StatusCode = 400;
        await ctx.Response.WriteAsJsonAsync(new { message = ex.Message, errors = ex.Errors });
    }
    catch (ConflictError ex)
    {
        ctx.Response.StatusCode = 409;
        await ctx.Response.WriteAsJsonAsync(new { message = ex.Message });
    }
    catch (Exception ex) when (ex.GetBaseException() is SqlException { Number: 1205 })
    {
        app.Logger.LogWarning("SQL deadlock 1205, trace {TraceId}", ctx.TraceIdentifier);
        ctx.Response.StatusCode = 409;
        await ctx.Response.WriteAsJsonAsync(new { message = "Giao dịch bị hủy do tranh chấp. Hãy tải lại trước khi thử lại.", traceId = ctx.TraceIdentifier });
    }
    catch (Exception ex) when ((ex as SqlException ?? ex.InnerException as SqlException) is { Number: not (2601 or 2627) } sql)
    {
        app.Logger.LogError("SQL error {Number}, trace {TraceId}", sql.Number, ctx.TraceIdentifier);
        ctx.Response.StatusCode = 503;
        await ctx.Response.WriteAsJsonAsync(new { message = "Không thể xác nhận kết quả. Hãy kiểm tra lại dữ liệu trước khi thử lại.", traceId = ctx.TraceIdentifier });
    }
    catch (DbUpdateException)
    {
        ctx.Response.StatusCode = 409;
        await ctx.Response.WriteAsJsonAsync(new { message = "Dữ liệu đã thay đổi. Hãy kiểm tra lại." });
    }
});

if (!demo) app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
if (!demo && initialize)
{
    using var scope = app.Services.CreateScope();
    var services = scope.ServiceProvider;
    await DatabaseBootstrap.Initialize(services.GetRequiredService<HotelDbContext>(),
        services.GetRequiredService<AccessService>(), seedDemo,
        app.Configuration["Bootstrap:Password"], app.Configuration["Bootstrap:DemoPassword"]);
}

app.MapControllers();
app.MapGet("/api/health", async (IServiceProvider services, CancellationToken cancellationToken) =>
{
    var database = services.GetService<HotelDbContext>();
    if (database is not null && !await database.Database.CanConnectAsync(cancellationToken))
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    return Results.Ok(new
    {
        rooms = demo ? "demo" : "sql",
        database = demo ? "disabled" : "connected",
        mode = demo ? "mock" : seedDemo ? "demo" : "production"
    });
});

app.Run();

public partial class Program { }
