using Microsoft.AspNetCore.Mvc;

namespace HangfireStudy.Api.Features.Auth;

/// <summary>Endpoints de autenticação.</summary>
[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public sealed class AuthController : ControllerBase
{
    private readonly AuthService _auth;

    public AuthController(AuthService auth) => _auth = auth;

    /// <summary>Cria um novo usuário e devolve um JWT pronto para uso.</summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<AuthResponse> Register([FromBody] RegisterDto dto, CancellationToken ct) =>
        _auth.RegisterAsync(dto, ct);

    /// <summary>Autentica um usuário existente.</summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public Task<AuthResponse> Login([FromBody] LoginDto dto, CancellationToken ct) =>
        _auth.LoginAsync(dto, ct);
}
