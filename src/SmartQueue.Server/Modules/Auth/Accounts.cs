using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using SmartQueue.Server.Infrastructure.Database;
using SmartQueue.Server.Infrastructure.Database.Entities;

namespace SmartQueue.Server.Modules.Auth;

public static class Accounts
{
    public static string Email(string? value) => value?.Trim().ToLowerInvariant() ?? "";

    public static bool Valid(string? name, string email, string? password) =>
        name?.Trim().Length is > 0 and <= 120 && email.Length <= 254 &&
        MailAddress.TryCreate(email, out var parsed) && parsed.Address == email &&
        !string.IsNullOrWhiteSpace(password) && password.Length <= 256;

    private static async Task<byte[]> Derive(string password, byte[] salt)
    {
        using var hash = new Argon2id(Encoding.UTF8.GetBytes(password))
        {
            Salt = salt,
            MemorySize = 19456,
            Iterations = 2,
            DegreeOfParallelism = 1
        };
        return await hash.GetBytesAsync(32);
    }

    public static async Task<string> Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        return $"argon2id:{Convert.ToBase64String(salt)}:{Convert.ToBase64String(await Derive(password, salt))}";
    }

    public static async Task<bool> Verify(string password, string? stored)
    {
        if (stored?.Split(':') is not ["argon2id", var salt, var expected]) return false;
        var hash = await Derive(password, Convert.FromBase64String(salt));
        return CryptographicOperations.FixedTimeEquals(hash, Convert.FromBase64String(expected));
    }

    public static async Task Bootstrap(WebApplication app)
    {
        var password = app.Configuration["Bootstrap:AdminPassword"];
        if (string.IsNullOrEmpty(password)) return;
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (await db.Users.AnyAsync(u => u.Enabled && u.RoleName == "ADMIN")) return;
        var admin = await db.Users.SingleAsync(u => u.Id == "AD01" && u.RoleName == "ADMIN" && u.PasswordHash == null);
        if (!Valid(admin.FullName, admin.Email, password)) throw new InvalidOperationException("Invalid admin password");
        admin.PasswordHash = await Hash(password);
        admin.Enabled = true;
        await db.SaveChangesAsync();
    }
}
