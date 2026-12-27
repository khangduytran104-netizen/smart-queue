using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SmartQueue.Server.Infrastructure.Database.Entities;

[Table("DisruptionOffers", Schema = "dbo")]
[PrimaryKey(nameof(Id))]
public sealed class DisruptionOffer
{
    [Column(TypeName = "bigint")]
    public long Id { get; set; }

    [Column(TypeName = "varchar(36)")]
    public string? AppointmentId { get; set; }

    [Column(TypeName = "varchar(36)")]
    public string? TicketId { get; set; }

    [Column(TypeName = "nvarchar(max)")]
    public required string Proposal { get; set; }

    [Column(TypeName = "datetime2")]
    public DateTime ExpiresUtc { get; set; }

    [Column(TypeName = "varchar(16)")]
    public required string Status { get; set; }
}
