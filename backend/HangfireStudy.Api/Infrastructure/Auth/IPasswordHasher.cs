namespace HangfireStudy.Api.Infrastructure.Auth;

/// <summary>
/// Abstração fina sobre a biblioteca de hash.
/// Permite trocar BCrypt por Argon2 no futuro sem mexer nos services.
/// </summary>
public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

/// <summary>Implementação baseada em <c>BCrypt.Net-Next</c>.</summary>
public sealed class BCryptPasswordHasher : IPasswordHasher
{
    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, workFactor: 11);

    public bool Verify(string password, string hash)
    {
        try { return BCrypt.Net.BCrypt.Verify(password, hash); }
        catch { return false; }
    }
}
