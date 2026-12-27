using System.Net.WebSockets;
using System.Text.Json;
using SmartQueue.Contracts.Events;

namespace SmartQueue.Server.Infrastructure.WebSockets;

public static class SocketEndpoint
{
    public static async Task Connect(HttpContext context)
    {
        if (!context.WebSockets.IsWebSocketRequest)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }

        using var socket = await context.WebSockets.AcceptWebSocketAsync();
        var message = new ConnectionReady("ready", DateTimeOffset.UtcNow);
        var data = JsonSerializer.SerializeToUtf8Bytes(message, JsonSerializerOptions.Web);
        var token = context.RequestAborted;
        try
        {
            await socket.SendAsync(data, WebSocketMessageType.Text, true, token);
            var frame = await socket.ReceiveAsync(new byte[256], token);
            var status = frame.MessageType == WebSocketMessageType.Close
                ? WebSocketCloseStatus.NormalClosure : WebSocketCloseStatus.InvalidMessageType;
            await socket.CloseOutputAsync(status, null, token);
        }
        catch (WebSocketException ex) when (ex.WebSocketErrorCode == WebSocketError.ConnectionClosedPrematurely)
        {
            // Browser tab closed without a close frame.
        }
    }
}
