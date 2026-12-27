using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SmartQueue.Server.Infrastructure.Database.Entities;

[Table("QueueCounters", Schema = "dbo")]
[PrimaryKey(nameof(StaffId), nameof(WorkDate))]
public sealed class QueueCounter
{
    [Column(TypeName = "varchar(36)")]
    public required string StaffId { get; set; }

    [Column(TypeName = "date")]
    public DateOnly WorkDate { get; set; }

    [Column(TypeName = "int")]
    public int LastNumber { get; set; }
}
