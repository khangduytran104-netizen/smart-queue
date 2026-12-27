using Microsoft.AspNetCore.Mvc.Testing;

namespace SmartQueue.IntegrationTests;

public class PageTests
{
    [Theory]
    [InlineData("/", "SmartQueue")]
    [InlineData("/Auth", "GR1")]
    [InlineData("/Admin", "GR1")]
    [InlineData("/Customer", "GR2")]
    [InlineData("/Staff", "GR3")]
    [InlineData("/Display", "GR4")]
    [InlineData("/_content/SmartQueue.Client/assets/site.css", "system-ui")]
    public async Task ServesClient(string path, string expected)
    {
        await using var server = new WebApplicationFactory<Program>();
        using var client = server.CreateClient();
        Assert.Contains(expected, await client.GetStringAsync(path));
    }
}
