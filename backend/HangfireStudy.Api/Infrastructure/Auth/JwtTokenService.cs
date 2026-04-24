using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using HangfireStudy.Api.Infrastructure.Data;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace HangfireStudy.Api.Infrastructure.Auth;

/// <summary>Gera tokens JWT assinados simetricamente (HS256).</summary>
public interface IJwtTokenService
{
    /// <summary>Gera um JWT para o usuário informado.</summary>
    /// <returns>Tupla (token codificado, expiração UTC).</returns>
    (string token, DateTime expiresAt) CreateToken(User user);
}

public sealed class JwtTokenService : IJwtTokenService
{
    private readonly JwtOptions _opt;

    public JwtTokenService(IOptions<JwtOptions> opt)
    {
        _opt = opt.Value;
        if (string.IsNullOrWhiteSpace(_opt.Key) || _opt.Key.Length < 32)
            throw new InvalidOperationException("JWT Key precisa ter pelo menos 32 caracteres.");
    }

    public (string token, DateTime expiresAt) CreateToken(User user)
    {
        var expires = DateTime.UtcNow.AddMinutes(_opt.ExpirationMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Email),
            new(ClaimTypes.Role, user.Role),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opt.Key));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var jwt = new JwtSecurityToken(
            issuer: _opt.Issuer,
            audience: _opt.Audience,
            claims: claims,
            expires: expires,
            signingCredentials: creds);

        var encoded = new JwtSecurityTokenHandler().WriteToken(jwt);
        return (encoded, expires);
    }
}
