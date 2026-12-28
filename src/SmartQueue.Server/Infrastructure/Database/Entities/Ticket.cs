using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SmartQueue.Server.Infrastructure.Database.Entities;

[Table("Tickets", Schema = "dbo")]
[PrimaryKey(nameof(Id))]
public sealed class Ticket
{
    [Column(TypeName = "varchar(36)")]
    public required string Id { get; set; }

    [Column(TypeName = "varchar(36)")]
    public string? AppointmentId { get; set; }

    [Column(TypeName = "varchar(36)")]
    public required string CustomerId { get; set; }

    [Column(TypeName = "varchar(36)")]
    public required string StaffId { get; set; }

    [Column(TypeName = "varchar(36)")]
    public required string DeskId { get; set; }

    [Column(TypeName = "date")]
    public DateOnly WorkDate { get; set; }

    [Column(TypeName = "varchar(36)")]
    public required string ServiceId { get; set; }
    public string? ServiceName { get; set; }

    [Column(TypeName = "int")]
    public int TicketNumber { get; set; }

    [Column(TypeName = "int")]
    public int DurationMinutes { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Price { get; set; }

    [Column(TypeName = "varchar(16)")]
    public required string Status { get; set; }

    [Column(TypeName = "datetime2"), DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public DateTime IssuedUtc { get; set; }

    [Column(TypeName = "datetime2")]
    public DateTime? CalledUtc { get; set; }

    [Column(TypeName = "datetime2")]
    public DateTime? StartedUtc { get; set; }

    [Column(TypeName = "datetime2")]
    public DateTime? FinishedUtc { get; set; }

    [Column(TypeName = "datetime2")]
    public DateTime? OnWayUtc { get; set; }

    [Column(TypeName = "datetime2")]
    public DateTime? PresentUtc { get; set; }

    [Column(TypeName = "datetime2")]
    public DateTime? FirstTurnUtc { get; set; }

    [Timestamp]
    public byte[] VersionStamp { get; set; } = [];

}
