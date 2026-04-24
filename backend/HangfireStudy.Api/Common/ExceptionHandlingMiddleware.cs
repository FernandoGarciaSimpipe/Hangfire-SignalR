using System.Net;
using Microsoft.AspNetCore.Mvc;

namespace HangfireStudy.Api.Common;

/// <summary>
/// Middleware global que converte exceções em <see cref="ProblemDetails"/>.
/// Garante que o cliente sempre receba JSON consistente em qualquer falha,
/// evitando vazar stack traces em produção.
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IHostEnvironment _env;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger,
        IHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task Invoke(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ApiException ex)
        {
            await WriteProblem(context, (int)ex.StatusCode, ex.Message, type: ex.GetType().Name);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro não tratado em {Path}", context.Request.Path);
            var detail = _env.IsDevelopment() ? ex.ToString() : "Ocorreu um erro inesperado.";
            await WriteProblem(context, (int)HttpStatusCode.InternalServerError, detail, type: "ServerError");
        }
    }

    private static Task WriteProblem(HttpContext ctx, int status, string detail, string type)
    {
        var problem = new ProblemDetails
        {
            Status = status,
            Title = ReasonPhrases(status),
            Detail = detail,
            Type = type,
            Instance = ctx.Request.Path
        };
        ctx.Response.StatusCode = status;
        ctx.Response.ContentType = "application/problem+json";
        return ctx.Response.WriteAsJsonAsync(problem);
    }

    private static string ReasonPhrases(int code) => code switch
    {
        400 => "Requisição inválida",
        401 => "Não autenticado",
        403 => "Acesso negado",
        404 => "Não encontrado",
        409 => "Conflito",
        _ => "Erro do servidor"
    };
}
