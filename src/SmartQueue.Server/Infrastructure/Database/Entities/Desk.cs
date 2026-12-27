using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SmartQueue.Server.Infrastructure.Database.Entities;

[Table("Desks", Schema = "dbo")]
[PrimaryKey(nameof(Id))]
public sealed class Desk
{
    [Column(TypeName = "varchar(36)")]
    public required string Id { get; set; }

    [Column(TypeName = "nvarchar(80)")]
    public required string DeskName { get; set; }

    [Column(TypeName = "varchar(12)")]
    public required string DeskStatus { get; set; }

    [Timestamp]
    public byte[] VersionStamp { get; set; } = [];
}
