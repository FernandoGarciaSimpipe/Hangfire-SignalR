using System.ComponentModel.DataAnnotations;

namespace HangfireStudy.Api.Infrastructure.Data;

/// <summary>
/// Usuário da aplicação. A autenticação é via JWT; senha é armazenada com hash BCrypt.
/// </summary>
public sealed class User
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>"admin" ou "user". Usado para proteger o Hangfire Dashboard.</summary>
    [Required, MaxLength(20)]
    public string Role { get; set; } = "user";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<JobRecord> Jobs { get; set; } = new List<JobRecord>();
}
