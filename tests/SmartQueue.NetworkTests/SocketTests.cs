using Microsoft.AspNetCore.Mvc.Testing;
using System.Net.WebSockets;
using System.Text.Json;

namespace SmartQueue.NetworkTests;

public class SocketTests
{
    [Fact]
    public async Task SendsReadyAndClosesCleanly()
    {
        await using var server = new WebApplicationFactory<Program>();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var socket = await server.Server.CreateWebSocketClient()
            .ConnectAsync(new Uri("ws://localhost/ws"), timeout.Token);
        var buffer = new byte[512];
        var frame = await socket.ReceiveAsync(buffer, timeout.Token);
        using var json = JsonDocument.Parse(buffer.AsMemory(0, frame.Count));
        Assert.Equal("ready", json.RootElement.GetProperty("type").GetString());
        await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, null, timeout.Token);
    }
}
