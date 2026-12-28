using System.Data;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SmartQueue.Server.Infrastructure.Database;

namespace SmartQueue.Server.Modules.Auth;

public sealed class WriteFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext invocation, EndpointFilterDelegate next)
    {
        var ctx = invocation.HttpContext;
        if (HttpMethods.IsGet(ctx.Request.Method) || HttpMethods.IsHead(ctx.Request.Method))
            return await next(invocation);
        var services = ctx.RequestServices;
        if (!ctx.Request.IsHttps || !await services.GetRequiredService<IAntiforgery>().IsRequestValidAsync(ctx))
            return Results.BadRequest("HTTPS_AND_CSRF_REQUIRED");
        var db = services.GetRequiredService<AppDbContext>();
        try
        {
            await using var tx = db.Database.IsRelational()
                ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable) : null;
            if (ctx.User.Identity!.IsAuthenticated)
            {
                var session = await db.Sessions.FindAsync(SessionAuth.Key(ctx.User));
                var now = services.GetRequiredService<TimeProvider>().GetUtcNow().UtcDateTime;
                if (session == null || session.RevokedUtc != null || session.ExpiresUtc <= now) return Results.Unauthorized();
                session.ExpiresUtc = now.AddMinutes(30);
                await db.SaveChangesAsync();
            }
            var result = await next(invocation);
            if (tx != null && result is not IStatusCodeHttpResult { StatusCode: >= 400 }) await tx.CommitAsync();
            return result;
        }
        catch (DbUpdateConcurrencyException) { return Results.Conflict("STALE_RECORD"); }
        catch (Exception ex) when (ex.GetBaseException() is SqlException { Number: 2601 or 2627 or 51001 or 1205 or 547 })
        {
            return Results.Conflict("DATA_CONFLICT");
        }
    }
}
