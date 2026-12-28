using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using SmartQueue.Server.Infrastructure.Database;
using SmartQueue.Server.Infrastructure.WebSockets;
using SmartQueue.Server.Modules.Auth;
using SmartQueue.Server.Modules.Users;
using SmartQueue.Server.Modules.Admin;
using SmartQueue.Server.Modules.Services;
using SmartQueue.Server.Modules.Shifts;
using SmartQueue.Server.Modules.Booking;
using SmartQueue.Server.Modules.Appointments;
using SmartQueue.Server.Modules.Queue;
using SmartQueue.Server.Modules.Tickets;
using SmartQueue.Server.Modules.Display;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages().AddApplicationPart(typeof(SmartQueue.Client.ClientAssembly).Assembly);
builder.Services.AddProblemDetails();
builder.Services.AddScoped<WorkRules>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddAuthentication("Session").AddScheme<AuthenticationSchemeOptions, SessionAuth>("Session", _ => { });
builder.Services.AddAuthorization();
builder.Services.AddAntiforgery(o => { o.HeaderName = "X-CSRF-Token"; o.Cookie.SecurePolicy = CookieSecurePolicy.Always; });
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("SmartQueue")));

var app = builder.Build();
await Accounts.Bootstrap(app);
app.UseExceptionHandler();
app.UseStaticFiles();
app.UseWebSockets();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/api/v1/health", async (AppDbContext db, CancellationToken token) =>
{
    try
    {
        await db.Services.AnyAsync(token);
        return Results.Text("READY");
    }
    catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException or InvalidOperationException)
    {
        return Results.Text("NOT_READY", statusCode: 503);
    }
});
app.MapGet("/ws", SocketEndpoint.Connect);
var api = app.MapGroup("/api/v1").AddEndpointFilter<WriteFilter>().AddEndpointFilter<VisitAccess>();
api.MapAuth();
api.MapUsers();
api.MapAdmin();
api.MapServices();
api.MapShifts();
api.MapBooking();
api.MapAppointments();
api.MapQueue();
api.MapTickets();
api.MapDisplay();
app.Run();

public partial class Program;
