using System.ComponentModel.DataAnnotations;

namespace HangfireStudy.Api.Features.Auth;

/// <summary>Payload de registro de novo usuário.</summary>
public sealed record RegisterDto(
    [Required, EmailAddress, MaxLength(200)] string Email,
    [Required, MinLength(6), MaxLength(100)] string Password);

/// <summary>Payload de login.</summary>
public sealed record LoginDto(
    [Required, EmailAddress, MaxLength(200)] string Email,
    [Required, MaxLength(100)] string Password);

/// <summary>Resposta padrão de autenticação.</summary>
/// <param name="Token">JWT Bearer.</param>
/// <param name="ExpiresAt">Expiração em UTC.</param>
/// <param name="Email">E-mail do usuário autenticado.</param>
/// <param name="Role">Role do usuário (<c>user</c> ou <c>admin</c>).</param>
public sealed record AuthResponse(string Token, DateTime ExpiresAt, string Email, string Role);
