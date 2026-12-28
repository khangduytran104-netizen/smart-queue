using System.Net.WebSockets;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SmartQueue.Contracts.Events;
using SmartQueue.Server.Infrastructure.Database;
using SmartQueue.Server.Modules.Auth;
using SmartQueue.Server.Modules.Shifts;

namespace SmartQueue.Server.Infrastructure.WebSockets;

public static class SocketEndpoint
{
    private record Subscription(string Type, string Channel);

    public static async Task Connect(HttpContext context, AppDbContext db, TimeProvider clock, WorkRules rules)
    {
        var request = context.Request;
        var origin = request.Headers.Origin.ToString();
        var authenticated = context.User.Identity!.IsAuthenticated;
        if (!context.WebSockets.IsWebSocketRequest)
        {
            context.Response.StatusCode = 400;
            return;
        }
        if ((authenticated || origin.Length > 0) &&
            (!request.IsHttps || !string.Equals(origin, $"https://{request.Host}", StringComparison.OrdinalIgnoreCase)) ||
            !authenticated && request.Cookies.ContainsKey(SessionAuth.Cookie))
        {
            context.Response.StatusCode = 403;
            return;
        }
        using var socket = await context.WebSockets.AcceptWebSocketAsync();
        var token = context.RequestAborted;
        var channels = new HashSet<string>();
        var key = authenticated ? SessionAuth.Key(context.User) : null;
        var buffer = new byte[2048];
        async Task Send(object data) => await socket.SendAsync(JsonSerializer.SerializeToUtf8Bytes(data,
            JsonSerializerOptions.Web), WebSocketMessageType.Text, true, token);
        async Task<bool> Allowed(string channel) => channel switch
        {
            "me" => authenticated,
            "board" => true,
            _ when channel.StartsWith("desk/", StringComparison.Ordinal) =>
                authenticated && await rules.CanManage(context.User, channel[5..]),
            _ => channel.StartsWith("queue/", StringComparison.Ordinal) || channel.StartsWith("availability/", StringComparison.Ordinal)
        };
        try
        {
            await Send(new ConnectionReady("ready", clock.GetUtcNow()));
            while (socket.State == WebSocketState.Open)
            {
                var pending = socket.ReceiveAsync(new ArraySegment<byte>(buffer), token);
                do
                {
                    if (authenticated) await Task.WhenAny(pending, Task.Delay(1000, token));
                    else await pending;
                    token.ThrowIfCancellationRequested();
                    var now = clock.GetUtcNow().UtcDateTime;
                    if (authenticated && !await db.Sessions.AnyAsync(s => s.TokenHash == key &&
                        s.RevokedUtc == null && s.ExpiresUtc > now, token))
                    {
                        await socket.CloseOutputAsync(WebSocketCloseStatus.PolicyViolation, "SESSION_EXPIRED", token);
                        return;
                    }
                    foreach (var channel in channels)
                        if (!await Allowed(channel))
                        {
                            await socket.CloseOutputAsync(WebSocketCloseStatus.PolicyViolation, "FORBIDDEN", token);
                            return;
                        }
                } while (!pending.IsCompleted);
                var frame = await pending;
                if (frame.MessageType == WebSocketMessageType.Close)
                {
                    await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, token);
                    return;
                }
                if (!frame.EndOfMessage || frame.MessageType != WebSocketMessageType.Text)
                {
                    await socket.CloseOutputAsync(WebSocketCloseStatus.InvalidMessageType, null, token);
                    return;
                }
                var sub = JsonSerializer.Deserialize<Subscription>(buffer.AsSpan(0, frame.Count), JsonSerializerOptions.Web);
                if (sub?.Channel is not { Length: > 0 and <= 200 } name || !await Allowed(name))
                    await Send(new { type = "ERROR", code = "FORBIDDEN" });
                else if (sub.Type == "UNSUBSCRIBE")
                {
                    channels.Remove(name);
                    await Send(new { type = "UNSUBSCRIBED", channel = name });
                }
                else if (sub.Type == "SUBSCRIBE" && channels.Count < 32)
                {
                    channels.Add(name);
                    var channelKey = name == "me" ? $"me/{SessionAuth.Id(context.User)}" : name;
                    var revision = await db.ChannelRevisions.Where(c => c.ChannelName == channelKey)
                        .Select(c => c.Revision).FirstOrDefaultAsync(token);
                    await Send(new { type = "SUBSCRIBED", channel = name, revision });
                }
                else await Send(new { type = "ERROR", code = "INVALID_MESSAGE" });
            }
        }
        catch (JsonException) { await socket.CloseOutputAsync(WebSocketCloseStatus.InvalidPayloadData, null, token); }
        catch (WebSocketException ex) when (ex.WebSocketErrorCode == WebSocketError.ConnectionClosedPrematurely) { }
    }
}
