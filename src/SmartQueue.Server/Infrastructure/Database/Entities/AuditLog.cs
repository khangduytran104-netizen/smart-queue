using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SmartQueue.Server.Infrastructure.Database.Entities;

[Table("AuditLogs", Schema = "dbo")]
[PrimaryKey(nameof(Id))]
public sealed class AuditLog
{
    [Column(TypeName = "bigint")]
    public long Id { get; set; }

    [Column(TypeName = "varchar(36)")]
    public string? ActorId { get; set; }

    [Column(TypeName = "varchar(100)")]
    public string? RequestId { get; set; }

    [Column(TypeName = "varchar(100)")]
    public required string ActionName { get; set; }

    [Column(TypeName = "varchar(36)")]
    public string? ResourceId { get; set; }

    [Column(TypeName = "varchar(60)")]
    public required string Outcome { get; set; }

    [Column(TypeName = "datetime2"), DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public DateTime CreatedUtc { get; set; }
}
