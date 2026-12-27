using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SmartQueue.Server.Infrastructure.Database.Entities;

[Table("Notifications", Schema = "dbo")]
[PrimaryKey(nameof(Id))]
public sealed class Notification
{
    [Column(TypeName = "bigint")]
    public long Id { get; set; }

    [Column(TypeName = "varchar(36)")]
    public required string UserId { get; set; }

    [Column(TypeName = "varchar(36)")]
    public string? AppointmentId { get; set; }

    [Column(TypeName = "varchar(36)")]
    public string? TicketId { get; set; }

    [Column(TypeName = "datetime2")]
    public DateTime? ScheduledUtc { get; set; }

    [Column(TypeName = "varchar(60)")]
    public required string EventName { get; set; }

    [Column(TypeName = "datetime2"), DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public DateTime CreatedUtc { get; set; }

    [Column(TypeName = "datetime2")]
    public DateTime? ReadUtc { get; set; }
}
