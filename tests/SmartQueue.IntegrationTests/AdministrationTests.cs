using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using SmartQueue.Contracts.Requests;
using System.Net;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SmartQueue.Server.Infrastructure.Database;
using SmartQueue.Server.Infrastructure.Database.Entities;
using SmartQueue.Server.Modules.Auth;
using SmartQueue.Server.Modules.Shifts;
using static System.Net.HttpStatusCode;

namespace SmartQueue.IntegrationTests;

public class AdministrationTests : IDisposable
{
    sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = new(2026, 8, 5, 2, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    readonly Clock clock = new();
    readonly WebApplicationFactory<Program> app;
    readonly HttpClient http;
    const string Password = "Sample!account-123";
    const string Day = "2026-08-05";
    const string Admin = "admin@example.org";

    public AdministrationTests()
    {
        var database = Guid.NewGuid().ToString();
        app = new WebApplicationFactory<Program>().WithWebHostBuilder(host => host.ConfigureServices(s =>
        {
            s.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            s.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(database));
            s.AddSingleton<TimeProvider>(clock);
        }));
        http = Client();
    }

    HttpClient Client() => app.CreateClient(new WebApplicationFactoryClientOptions
    { BaseAddress = new Uri("https://localhost/api/v1/"), AllowAutoRedirect = false });

    public void Dispose() { http.Dispose(); app.Dispose(); }

    static async Task<JsonElement> Write(HttpClient client, string path, object body, HttpStatusCode expected = OK,
        string method = "POST")
    {
        var csrf = await client.GetFromJsonAsync<JsonElement>("auth/csrf");
        using var request = new HttpRequestMessage(new HttpMethod(method), path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-Token", csrf.GetProperty("token").GetString());
        using var r = await client.SendAsync(request);
        var text = await r.Content.ReadAsStringAsync();
        Assert.True(r.StatusCode == expected, $"{method} {path}: {r.StatusCode} {text}");
        return string.IsNullOrEmpty(text) ? default : JsonSerializer.Deserialize<JsonElement>(text);
    }

    async Task LoginAdmin()
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Users.Add(new User
        {
            Id = "AD",
            FullName = "Admin",
            Email = Admin,
            RoleName = "ADMIN",
            Enabled = true,
            PasswordHash = await Accounts.Hash(Password)
        });
        await db.SaveChangesAsync();
        var result = await Write(http, "auth/login", new { email = Admin, password = Password });
        Assert.Equal("/Admin", result.GetProperty("page").GetString());
        Assert.Equal(OK, (await http.GetAsync("/Admin")).StatusCode);
    }

    [Fact]
    public async Task AccountsAndSessions()
    {
        var input = new { fullName = " An ", email = " An@Example.org ", password = Password, roleName = "ADMIN" };
        await Write(http, "auth/register", new { email = "bad", fullName = "", password = "" }, BadRequest);
        await Write(http, "auth/register", input, Created);
        await Write(http, "auth/register", new { fullName = "A", email = "an@example.org", password = Password }, Conflict);
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = Assert.Single(db.Users);
        Assert.Equal("an@example.org", user.Email);
        Assert.Equal("CUSTOMER", user.RoleName);
        Assert.StartsWith("argon2id:", user.PasswordHash);
        await Write(http, "auth/login", new { input.email, password = "bad" }, Unauthorized);
        var login = await Write(http, "auth/login", input);
        Assert.Equal("/Customer", login.GetProperty("page").GetString());
        Assert.Equal(OK, (await http.GetAsync("/Customer")).StatusCode);
        Assert.Equal(Forbidden, (await http.GetAsync("admin/staff")).StatusCode);
        Assert.Equal(BadRequest, (await http.PostAsJsonAsync("auth/logout", new { })).StatusCode);
        using var other = Client();
        await Write(other, "auth/login", input);
        await Write(http, "auth/logout", new { }, NoContent);
        Assert.Single(db.Sessions.Where(s => s.RevokedUtc != null));
        Assert.Equal(Unauthorized, (await http.GetAsync("me")).StatusCode);
        Assert.Equal(OK, (await other.GetAsync("me")).StatusCode);
        clock.Now = clock.Now.AddMinutes(30);
        Assert.Equal(Unauthorized, (await other.GetAsync("me")).StatusCode);
    }

    [Fact]
    public async Task ProtectsExistingAppointments()
    {
        await LoginAdmin();
        var customer = new { fullName = "An", email = "an@example.org", password = Password };
        var owner = (await Write(http, "auth/register", customer, Created)).GetProperty("id").GetString()!;
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Appointments.Add(new Appointment
        {
            Id = "A",
            CustomerId = owner,
            StaffId = "NV",
            DeskId = "Q",
            ShiftId = "C",
            WorkDate = DateOnly.Parse(Day),
            Starts = new(11, 0),
            Ends = new(11, 30),
            ServiceId = "DV",
            Status = "CONFIRMED"
        });
        await db.SaveChangesAsync();
        using var b = Client();
        var other = new { fullName = "B", email = "b@example.org", password = Password };
        await Write(b, "auth/register", other, Created);
        await Write(b, "auth/login", other);
        Assert.Equal(Forbidden, (await b.GetAsync("appointments/A")).StatusCode);
        await Write(b, "appointments/A/cancel", new { expectedVersion = "" }, Forbidden);
        using var a = Client();
        await Write(a, "auth/login", customer);
        var appointment = await a.GetFromJsonAsync<JsonElement>("appointments/A");
        Assert.Equal("CONFIRMED", appointment.GetProperty("status").GetString());
        await Write(a, "appointments/A/cancel", new { expectedVersion = appointment.GetProperty("versionStamp") });
    }

    [Fact]
    public async Task ConfigurationAndDeskPolicies()
    {
        await LoginAdmin();
        await Write(http, "admin/services", new { name = " ", durationMinutes = 0, price = -1 }, BadRequest);
        var service = new { name = "Tư vấn", durationMinutes = 30, price = 30000 };
        var dv = (await Write(http, "admin/services", service)).GetProperty("id").GetString()!;
        var staff = new { fullName = "Lan", email = "lan@example.org", password = Password, serviceIds = new[] { dv } };
        var nv = (await Write(http, "admin/staff", staff)).GetProperty("id").GetString()!;
        var q = (await Write(http, "admin/desks", new { name = "Q1" })).GetProperty("id").GetString()!;
        await Write(http, "admin/desks/" + q, new { name = "Q01" }, OK, "PUT");
        var shift = new { staffId = nv, deskId = q, workDate = Day, starts = "08:00", ends = "17:00", breakStart = "12:00", breakEnd = "13:00" };
        var id = (await Write(http, "admin/shifts", shift)).GetProperty("id").GetString()!;
        await Write(http, "admin/shifts", shift, Conflict);
        await Write(http, "admin/shifts", shift with { breakEnd = "11:00" }, BadRequest);
        await Write(http, $"admin/days-off/{nv}/2026-08-06", new { }, NoContent, "PUT");
        await Write(http, "admin/shifts", shift with { workDate = "2026-08-06" }, Conflict);
        using var employee = Client();
        await Write(employee, "auth/login", staff);
        Assert.Equal(OK, (await employee.GetAsync("/Staff")).StatusCode);
        await Write(employee, "desks/other/status", new { status = "PAUSED" }, Forbidden, "PATCH");
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var rules = scope.ServiceProvider.GetRequiredService<WorkRules>();
        var row = Assert.Single(db.Shifts);
        Assert.True(WorkRules.Fits(row, new(11, 30), 30));
        Assert.False(WorkRules.Fits(row, new(11, 45), 30));
        Assert.True(WorkRules.Fits(row, new(13, 0), 30));
        Assert.True(await rules.CanIssue(nv, dv));
        await Write(employee, $"desks/{q}/status", new { status = "PAUSED" }, OK, "PATCH");
        Assert.False(await rules.CanIssue(nv, dv));
        Assert.False(await rules.CanCall(q));
        await Write(http, $"desks/{q}/status", new { status = "OPEN" }, OK, "PATCH");
        Assert.True(await rules.CanCall(q));
        db.Appointments.Add(new Appointment
        {
            Id = "A",
            CustomerId = "KH",
            StaffId = nv,
            DeskId = q,
            ShiftId = id,
            WorkDate = DateOnly.Parse(Day),
            Starts = new(16, 0),
            Ends = new(16, 30),
            ServiceId = dv,
            Status = "CONFIRMED",
            ServiceName = service.name,
            Price = service.price,
            DurationMinutes = 30
        });
        await db.SaveChangesAsync();
        await Write(http, "admin/shifts/" + id, shift with { ends = "15:00" }, Conflict, "PUT");
        await Write(http, "admin/staff/" + nv, staff with { serviceIds = Array.Empty<string>() }, Conflict, "PUT");
        await Write(http, "admin/staff/" + nv, new { staff.fullName, staff.email, staff.serviceIds, accepting = false }, OK, "PUT");
        Assert.False(await rules.CanIssue(nv, dv));
        Assert.True(await rules.CanCall(q));
        await Write(http, "admin/services/" + dv, new { name = "New", price = 1, durationMinutes = 15, accepting = false }, OK, "PUT");
        Assert.Empty(await http.GetFromJsonAsync<JsonElement[]>("services") ?? throw new Exception());
        var saved = await db.Appointments.AsNoTracking().SingleAsync();
        Assert.Equal(service.name, saved.ServiceName);
        Assert.Equal(30000, saved.Price);
        Assert.Equal(30, saved.DurationMinutes);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PrivateSocketStopsOnLogoutOrExpiry(bool logout)
    {
        var account = new { fullName = "An", email = "an@example.org", password = Password };
        await Write(http, "auth/register", account, Created);
        var csrf = await http.GetFromJsonAsync<JsonElement>("auth/csrf");
        http.DefaultRequestHeaders.Add("X-CSRF-Token", csrf.GetProperty("token").GetString());
        var login = await http.PostAsJsonAsync("auth/login", account);
        http.DefaultRequestHeaders.Remove("X-CSRF-Token");
        var cookie = login.Headers.GetValues("Set-Cookie").Single(x => x.StartsWith("__Host-sq="));
        Assert.Contains("secure", cookie.ToLowerInvariant());
        Assert.Contains("httponly", cookie.ToLowerInvariant());
        Assert.Contains("samesite=strict", cookie.ToLowerInvariant());
        var ws = app.Server.CreateWebSocketClient();
        ws.ConfigureRequest = r =>
        {
            r.Headers["Cookie"] = cookie.Split(';')[0];
            r.Headers["Origin"] = "https://localhost";
        };
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(12));
        var token = timeout.Token;
        using var socket = await ws.ConnectAsync(new Uri("wss://localhost/ws"), token);
        var buffer = new byte[1024];
        async Task<string> Receive()
        {
            var frame = await socket.ReceiveAsync(buffer, token);
            return Encoding.UTF8.GetString(buffer, 0, frame.Count);
        }
        Assert.Contains("ready", await Receive());
        foreach (var channel in new[] { "desk/Q02", "me" })
        {
            await socket.SendAsync(JsonSerializer.SerializeToUtf8Bytes(new { type = "SUBSCRIBE", channel }),
                WebSocketMessageType.Text, true, token);
            Assert.Contains(channel == "me" ? "SUBSCRIBED" : "FORBIDDEN", await Receive());
        }
        if (logout) await Write(http, "auth/logout", new { }, NoContent);
        else clock.Now = clock.Now.AddMinutes(31);
        var close = await socket.ReceiveAsync(buffer, token);
        Assert.Equal(WebSocketCloseStatus.PolicyViolation, close.CloseStatus);
        using var replay = Client();
        replay.DefaultRequestHeaders.Add("Cookie", cookie.Split(';')[0]);
        Assert.Equal(Unauthorized, (await replay.GetAsync("me", token)).StatusCode);
    }

    [Theory]
    [InlineData("/Admin")]
    [InlineData("/Staff")]
    [InlineData("/Customer")]
    public async Task AnonymousIsRedirected(string path)
    {
        var result = await http.GetAsync(path);
        Assert.Equal(Redirect, result.StatusCode);
        Assert.Equal("/Auth", result.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task PausingOnlyBlocksNewVisitsAndCallsForAssignedDesk()
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var date = DateOnly.Parse(Day);
        foreach (var desk in new[] { "Q1", "Q2" })
        {
            db.Shifts.Add(new Shift
            {
                Id = desk,
                DeskId = desk,
                StaffId = "NV" + desk,
                WorkDate = date,
                Starts = new(8, 0),
                Ends = new(17, 0),
                ShiftStatus = desk == "Q1" ? "PAUSED" : "OPEN"
            });
        }
        db.Tickets.Add(new Ticket
        {
            Id = "T",
            StaffId = "NVQ1",
            DeskId = "Q1",
            WorkDate = date,
            CustomerId = "KH",
            ServiceId = "DV",
            TicketNumber = 1,
            Status = "SERVING"
        });
        db.Appointments.Add(new Appointment
        {
            Id = "A",
            StaffId = "NVQ1",
            DeskId = "Q1",
            WorkDate = date,
            CustomerId = "KH",
            ServiceId = "DV",
            ShiftId = "Q1",
            Status = "CONFIRMED"
        });
        await db.SaveChangesAsync();

        async Task<int?> Guard(string path, string user, string role)
        {
            using var requestScope = app.Services.CreateScope();
            var ctx = new DefaultHttpContext
            {
                RequestServices = requestScope.ServiceProvider,
                User = new ClaimsPrincipal(new ClaimsIdentity(new Claim[] {
                    new(ClaimTypes.NameIdentifier,user),new(ClaimTypes.Role,role)
                }, "test"))
            };
            ctx.Request.Method = "POST";
            ctx.Request.Path = "/api/v1/" + path;
            var input = new DefaultEndpointFilterInvocationContext(ctx, new IssueTicket("NVQ1", "DV"));
            var response = await new VisitAccess().InvokeAsync(input, _ => ValueTask.FromResult<object?>(Results.Ok()));
            await ((IResult)response!).ExecuteAsync(ctx);
            return ctx.Response.StatusCode;
        }
        Assert.Equal(409, await Guard("tickets", "KH", "CUSTOMER"));
        Assert.Equal(409, await Guard("desks/Q1/call-next", "NVQ1", "STAFF"));
        Assert.Equal(403, await Guard("desks/Q2/call-next", "NVQ1", "STAFF"));
        Assert.Equal(200, await Guard("desks/Q2/call-next", "NVQ2", "STAFF"));
        Assert.Equal(200, await Guard("tickets/T/complete", "NVQ1", "STAFF"));
        Assert.Equal(403, await Guard("tickets/T/complete", "NVQ2", "STAFF"));
        Assert.Equal(200, await Guard("appointments/A/check-in", "KH", "CUSTOMER"));
        var ticket = await db.Tickets.SingleAsync();
        ticket.Status = "WAITING";
        await db.SaveChangesAsync();
        Assert.Equal(200, await Guard("tickets/T/leave", "KH", "CUSTOMER"));
        Assert.Equal(403, await Guard("tickets/T/leave", "OTHER", "CUSTOMER"));
    }

    [Theory]
    [InlineData("Bad", "invalid", "abc")]
    [InlineData(" ", "valid@example.org", "abc")]
    [InlineData("An", "valid@example.org", " ")]
    public async Task RejectsInvalidRegistration(string fullName, string email, string password)
    {
        await Write(http, "auth/register", new { fullName, email, password }, BadRequest);
        using var scope = app.Services.CreateScope();
        Assert.Empty(scope.ServiceProvider.GetRequiredService<AppDbContext>().Users);
    }

    [Fact]
    public async Task InvalidConfigurationIsRejected()
    {
        await LoginAdmin();
        foreach (var input in new[]{
            new {name="X",durationMinutes=0,price=10m},
            new {name="X",durationMinutes=10,price=-1m},
            new {name="X",durationMinutes=10,price=2.5m},
            new {name=" ",durationMinutes=10,price=10m}
        }) await Write(http, "admin/services", input, BadRequest);
        await Write(http, "admin/desks", new { name = " " }, BadRequest);
        await Write(http, "admin/staff", new { fullName = "A", email = "a@example.org", password = Password, serviceIds = new[] { "missing" } }, BadRequest);
    }
}
