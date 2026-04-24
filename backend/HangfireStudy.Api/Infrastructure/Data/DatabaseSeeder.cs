using HangfireStudy.Api.Infrastructure.Auth;

namespace HangfireStudy.Api.Infrastructure.Data;

/// <summary>
/// Garante que o banco tenha um usuário admin de testes.
/// Executado uma vez no startup; idempotente.
/// </summary>
public static class DatabaseSeeder
{
    public const string AdminEmail = "admin@local";
    public const string AdminPassword = "Admin#123";

    public static async Task SeedAsync(AppDbContext db, IPasswordHasher hasher, CancellationToken ct = default)
    {
        await db.Database.EnsureCreatedAsync(ct);

        if (!db.Users.Any(u => u.Email == AdminEmail))
        {
            db.Users.Add(new User
            {
                Email = AdminEmail,
                PasswordHash = hasher.Hash(AdminPassword),
                Role = "admin"
            });
            await db.SaveChangesAsync(ct);
        }
    }
}
