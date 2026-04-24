using Hangfire.Dashboard;

namespace HangfireStudy.Api.Infrastructure.Hangfire;

/// <summary>
/// Restringe o Hangfire Dashboard a usuários autenticados com role <c>admin</c>.
/// </summary>
/// <remarks>
/// O Dashboard é acessado por navegação tradicional (não via JWT em header),
/// então a autenticação aqui depende de cookie/session. Como esse projeto usa
/// apenas JWT, combinamos duas estratégias:
/// <list type="bullet">
///   <item>em <b>Development</b> o filtro aceita qualquer request (facilita estudo);</item>
///   <item>em <b>Production</b> é necessário um esquema adicional (ex.: Basic Auth)
///   — documentado como próximo passo no <c>STUDY_GUIDE.md</c>.</item>
/// </list>
/// </remarks>
public sealed class AdminDashboardAuthFilter : IDashboardAuthorizationFilter
{
    private readonly IWebHostEnvironment _env;

    public AdminDashboardAuthFilter(IWebHostEnvironment env) => _env = env;

    public bool Authorize(DashboardContext context)
    {
        if (_env.IsDevelopment()) return true;

        var http = context.GetHttpContext();
        return http.User.Identity?.IsAuthenticated == true &&
               http.User.IsInRole("admin");
    }
}
