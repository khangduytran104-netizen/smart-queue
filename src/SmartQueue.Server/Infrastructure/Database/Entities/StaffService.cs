using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SmartQueue.Server.Infrastructure.Database.Entities;

[Table("StaffServices", Schema = "dbo")]
[PrimaryKey(nameof(StaffId), nameof(ServiceId))]
public sealed class StaffService
{
    public bool Active { get; set; } = true;
    [Column(TypeName = "varchar(36)")]
    public required string StaffId { get; set; }

    [Column(TypeName = "varchar(36)")]
    public required string ServiceId { get; set; }
}
