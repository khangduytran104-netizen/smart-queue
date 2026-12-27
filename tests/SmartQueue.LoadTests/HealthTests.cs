using Microsoft.AspNetCore.Mvc.Testing;

namespace SmartQueue.LoadTests;

public class HealthTests
{
    [Fact]
    public async Task HandlesThirtyHealthRequests()
    {
        await using var server = new WebApplicationFactory<Program>();
        using var client = server.CreateClient();
        var replies = await Task.WhenAll(Enumerable.Range(0, 30).Select(_ => client.GetStringAsync("/health")));
        Assert.All(replies, text => Assert.Contains("\"ok\"", text));
    }
}
