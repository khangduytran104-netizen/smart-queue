using SmartQueue.Contracts.Requests;
using SmartQueue.Server.Infrastructure.Database;
using SmartQueue.Server.Modules.Shifts;

namespace SmartQueue.Server.Modules.Auth;

// Runs inside the write transaction, before GR2/GR3 handlers.
public sealed class VisitAccess : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext invocation, EndpointFilterDelegate next)
    {
        var ctx = invocation.HttpContext;
        var path = ctx.Request.Path.Value!.TrimEnd('/').Split('/');
        var resource = path.ElementAtOrDefault(3)?.ToLowerInvariant();
        var operation = path.ElementAtOrDefault(5)?.ToLowerInvariant();
        if (path.Length < 4 || resource is not ("appointments" or "tickets" or "desks"))
            return await next(invocation);
        if (!ctx.User.Identity!.IsAuthenticated) return Results.Unauthorized();
        var rules = ctx.RequestServices.GetRequiredService<WorkRules>();
        var db = ctx.RequestServices.GetRequiredService<AppDbContext>();
        var user = SessionAuth.Id(ctx.User);
        if (path.Length == 4 && resource == "tickets" && HttpMethods.IsPost(ctx.Request.Method))
        {
            if (!ctx.User.IsInRole("CUSTOMER")) return Results.Forbid();
            var request = invocation.Arguments.OfType<IssueTicket>().SingleOrDefault();
            if (request == null || !await rules.CanIssue(request.StaffId, request.ServiceId))
                return Results.Conflict("NOT_ACCEPTING");
        }
        if (path.Length < 5)
        {
            if (resource == "appointments" && !ctx.User.IsInRole("CUSTOMER")) return Results.Forbid();
            return await next(invocation);
        }
        var id = path[4];
        if (resource == "desks")
        {
            if (!await rules.CanManage(ctx.User, id)) return Results.Forbid();
            if (operation == "call-next" && !ctx.User.IsInRole("STAFF")) return Results.Forbid();
            if (operation == "call-next" && !await rules.CanCall(id))
                return Results.Conflict("DESK_UNAVAILABLE");
        }
        else if (resource == "appointments")
        {
            var booking = await db.Appointments.FindAsync(id);
            if (booking == null) return Results.NotFound();
            var own = ctx.User.IsInRole("CUSTOMER") && booking.CustomerId == user;
            var assigned = ctx.User.IsInRole("STAFF") && booking.StaffId == user &&
                (HttpMethods.IsGet(ctx.Request.Method) || operation == "check-in");
            if (!own && !assigned) return Results.Forbid();
        }
        else
        {
            var ticket = await db.Tickets.FindAsync(id);
            if (ticket == null) return Results.NotFound();
            var own = ctx.User.IsInRole("CUSTOMER") && ticket.CustomerId == user &&
                (HttpMethods.IsGet(ctx.Request.Method) || operation == "leave");
            var assigned = ctx.User.IsInRole("STAFF") && ticket.StaffId == user &&
                operation != "leave" && await rules.CanManage(ctx.User, ticket.DeskId);
            if (!own && !assigned) return Results.Forbid();
        }
        return await next(invocation);
    }
}
