using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SmartQueue.Server.Infrastructure.Database.Entities;

[Table("Users", Schema = "dbo")]
[PrimaryKey(nameof(Id))]
public sealed class User
{
    public bool Accepting { get; set; } = true;
    [Column(TypeName = "varchar(36)")]
    public required string Id { get; set; }

    [Column(TypeName = "nvarchar(120)")]
    public required string FullName { get; set; }

    [Column(TypeName = "nvarchar(254)")]
    public required string Email { get; set; }

    [Column(TypeName = "varchar(512)")]
    public string? PasswordHash { get; set; }

    [Column(TypeName = "bit")]
    public bool Enabled { get; set; }

    [Column(TypeName = "varchar(10)")]
    public required string RoleName { get; set; }
}
