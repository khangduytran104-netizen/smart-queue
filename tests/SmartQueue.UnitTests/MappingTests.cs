using Microsoft.EntityFrameworkCore;
using SmartQueue.Server.Infrastructure.Database;

namespace SmartQueue.UnitTests;

public class MappingTests
{
    [Fact]
    public void MapsBusinessTablesAndConcurrencyTokens()
    {
        using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=localhost;Database=SmartQueueDB").Options);
        var tables = db.Model.GetEntityTypes().ToArray();
        Assert.Equal(14, tables.Length);
        Assert.All(tables, t => Assert.NotNull(t.FindPrimaryKey()));
        Assert.Contains("[dbo].[Appointments]", db.Appointments.ToQueryString());
        Assert.Contains(db.Tickets.EntityType.GetProperties(), p => p.Name == "VersionStamp" && p.IsConcurrencyToken);
    }
}
