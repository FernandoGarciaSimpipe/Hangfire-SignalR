using HangfireStudy.Api.Common;
using HangfireStudy.Api.Infrastructure.Auth;
using HangfireStudy.Api.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HangfireStudy.Api.Features.Auth;

/// <summary>Regras de negócio de autenticação/registro.</summary>
public sealed class AuthService
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtTokenService _jwt;

    public AuthService(AppDbContext db, IPasswordHasher hasher, IJwtTokenService jwt)
    {
        _db = db;
        _hasher = hasher;
        _jwt = jwt;
    }

    /// <summary>Cria um novo usuário com role <c>user</c>.</summary>
    /// <exception cref="ConflictException">Se já existe usuário com mesmo e-mail.</exception>
    public async Task<AuthResponse> RegisterAsync(RegisterDto dto, CancellationToken ct)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == email, ct))
            throw new ConflictException("E-mail já cadastrado.");

        var user = new User
        {
            Email = email,
            PasswordHash = _hasher.Hash(dto.Password),
            Role = "user"
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        return BuildResponse(user);
    }

    /// <summary>Autentica e devolve o JWT.</summary>
    /// <exception cref="UnauthorizedException">Credenciais inválidas.</exception>
    public async Task<AuthResponse> LoginAsync(LoginDto dto, CancellationToken ct)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email, ct)
                   ?? throw new UnauthorizedException("Credenciais inválidas.");

        if (!_hasher.Verify(dto.Password, user.PasswordHash))
            throw new UnauthorizedException("Credenciais inválidas.");

        return BuildResponse(user);
    }

    private AuthResponse BuildResponse(User user)
    {
        var (token, expires) = _jwt.CreateToken(user);
        return new AuthResponse(token, expires, user.Email, user.Role);
    }
}
