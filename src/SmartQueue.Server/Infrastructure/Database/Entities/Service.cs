using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SmartQueue.Server.Infrastructure.Database.Entities;

[Table("Services", Schema = "dbo")]
[PrimaryKey(nameof(Id))]
public sealed class Service
{
    [Column(TypeName = "varchar(36)")]
    public required string Id { get; set; }

    [Column(TypeName = "nvarchar(120)")]
    public required string ServiceName { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Price { get; set; }

    [Column(TypeName = "int")]
    public int DurationMinutes { get; set; }

    [Column(TypeName = "bit")]
    public bool Accepting { get; set; } = true;

    [Timestamp]
    public byte[] VersionStamp { get; set; } = [];
}
