using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SmartQueue.Server.Infrastructure.Database.Entities;

[Table("Appointments", Schema = "dbo")]
[PrimaryKey(nameof(Id))]
public sealed class Appointment
{
    [Column(TypeName = "varchar(36)")]
    public required string Id { get; set; }

    [Column(TypeName = "varchar(36)")]
    public required string CustomerId { get; set; }

    [Column(TypeName = "varchar(36)")]
    public required string StaffId { get; set; }

    [Column(TypeName = "varchar(36)")]
    public required string DeskId { get; set; }

    [Column(TypeName = "varchar(36)")]
    public required string ShiftId { get; set; }

    [Column(TypeName = "date")]
    public DateOnly WorkDate { get; set; }

    [Column(TypeName = "varchar(36)")]
    public required string ServiceId { get; set; }
    public string? ServiceName { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Price { get; set; }

    [Column(TypeName = "int")]
    public int DurationMinutes { get; set; }

    [Column(TypeName = "time(0)")]
    public TimeOnly Starts { get; set; }

    [Column(TypeName = "time(0)")]
    public TimeOnly Ends { get; set; }

    [Column(TypeName = "nvarchar(1000)")]
    public string? Notes { get; set; }

    [Column(TypeName = "varchar(16)")]
    public required string Status { get; set; }

    [Timestamp]
    public byte[] VersionStamp { get; set; } = [];
}
