using System.Net;

namespace HangfireStudy.Api.Common;

/// <summary>
/// Exceção de domínio/negócio com código HTTP associado.
/// O <see cref="ExceptionHandlingMiddleware"/> traduz para <c>ProblemDetails</c>.
/// </summary>
/// <remarks>
/// Use as subclasses (<see cref="NotFoundException"/>, <see cref="ForbiddenException"/>,
/// <see cref="ValidationException"/>, <see cref="ConflictException"/>) em vez de lançar
/// <see cref="ApiException"/> diretamente — isso deixa o intent mais claro na chamada.
/// </remarks>
public class ApiException : Exception
{
    public HttpStatusCode StatusCode { get; }

    public ApiException(HttpStatusCode statusCode, string message) : base(message)
    {
        StatusCode = statusCode;
    }
}

/// <summary>Recurso solicitado não existe. Mapeia para HTTP 404.</summary>
public sealed class NotFoundException(string message)
    : ApiException(HttpStatusCode.NotFound, message);

/// <summary>Usuário autenticado não tem permissão sobre o recurso. HTTP 403.</summary>
public sealed class ForbiddenException(string message)
    : ApiException(HttpStatusCode.Forbidden, message);

/// <summary>Erro de validação de entrada. HTTP 400.</summary>
public sealed class ValidationException(string message)
    : ApiException(HttpStatusCode.BadRequest, message);

/// <summary>Conflito de estado (ex.: e-mail já cadastrado, job em estado inválido). HTTP 409.</summary>
public sealed class ConflictException(string message)
    : ApiException(HttpStatusCode.Conflict, message);

/// <summary>Falha de autenticação. HTTP 401.</summary>
public sealed class UnauthorizedException(string message)
    : ApiException(HttpStatusCode.Unauthorized, message);
