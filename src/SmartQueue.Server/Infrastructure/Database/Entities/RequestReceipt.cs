using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SmartQueue.Server.Infrastructure.Database.Entities;

[Table("RequestReceipts", Schema = "dbo")]
[PrimaryKey(nameof(UserId), nameof(RequestId))]
public sealed class RequestReceipt
{
    [Column(TypeName = "varchar(36)")]
    public required string UserId { get; set; }

    [Column(TypeName = "varchar(100)")]
    public required string RequestId { get; set; }

    [Column(TypeName = "binary(32)")]
    public required byte[] RequestHash { get; set; }

    [Column(TypeName = "smallint")]
    public short HttpStatus { get; set; }

    [Column(TypeName = "nvarchar(max)")]
    public required string ResponseBody { get; set; }

    [Column(TypeName = "datetime2")]
    public DateTime ExpiresUtc { get; set; }
}
