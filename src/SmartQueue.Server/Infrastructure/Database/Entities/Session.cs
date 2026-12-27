using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SmartQueue.Server.Infrastructure.Database.Entities;

[Table("Sessions", Schema = "dbo")]
[PrimaryKey(nameof(TokenHash))]
public sealed class Session
{
    [Column(TypeName = "binary(32)")]
    public required byte[] TokenHash { get; set; }

    [Column(TypeName = "varchar(36)")]
    public required string UserId { get; set; }

    [Column(TypeName = "datetime2")]
    public DateTime ExpiresUtc { get; set; }

    [Column(TypeName = "datetime2")]
    public DateTime? RevokedUtc { get; set; }
}
