using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SmartQueue.Server.Infrastructure.Database.Entities;

[Table("ChannelRevisions", Schema = "dbo")]
[PrimaryKey(nameof(ChannelName))]
public sealed class ChannelRevision
{
    [Column(TypeName = "varchar(200)")]
    public required string ChannelName { get; set; }

    [Column(TypeName = "bigint")]
    public long Revision { get; set; }
}
