using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartQueue.Server.Infrastructure.Database.Entities;

[Table("DaysOff", Schema = "dbo")]
[PrimaryKey(nameof(StaffId), nameof(WorkDate))]
public sealed class DayOff
{
    [Column(TypeName = "varchar(36)")]
    public required string StaffId { get; set; }
    public DateOnly WorkDate { get; set; }
}
