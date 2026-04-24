namespace HangfireStudy.Api.Infrastructure.Auth;

/// <summary>Configurações do JWT. Lidas da seção <c>"Jwt"</c> do appsettings.</summary>
public sealed class JwtOptions
{
    public string Issuer { get; set; } = "HangfireStudy";
    public string Audience { get; set; } = "HangfireStudy.Clients";

    /// <summary>Chave simétrica. Em produção deve vir de secret manager / variável de ambiente.</summary>
    public string Key { get; set; } = string.Empty;

    public int ExpirationMinutes { get; set; } = 60 * 8;
}
