using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SmartQueue.Server.Infrastructure.Database.Entities;

[Table("Shifts", Schema = "dbo")]
[PrimaryKey(nameof(Id))]
public sealed class Shift
{
    [Column(TypeName = "varchar(36)")]
    public required string Id { get; set; }

    [Column(TypeName = "varchar(36)")]
    public required string StaffId { get; set; }

    [Column(TypeName = "varchar(36)")]
    public required string DeskId { get; set; }

    [Column(TypeName = "date")]
    public DateOnly WorkDate { get; set; }

    [Column(TypeName = "time(0)")]
    public TimeOnly Starts { get; set; }

    [Column(TypeName = "time(0)")]
    public TimeOnly Ends { get; set; }

    [Column(TypeName = "time(0)")]
    public TimeOnly? BreakStart { get; set; }

    [Column(TypeName = "time(0)")]
    public TimeOnly? BreakEnd { get; set; }

    [Column(TypeName = "varchar(12)")]
    public required string ShiftStatus { get; set; }
}
