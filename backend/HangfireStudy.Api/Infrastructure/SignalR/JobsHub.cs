using HangfireStudy.Api.Common;
using HangfireStudy.Api.Infrastructure.Auth;
using HangfireStudy.Api.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace HangfireStudy.Api.Infrastructure.SignalR;

/// <summary>
/// Hub SignalR para notificações de progresso de jobs.
/// Cada conexão precisa se inscrever explicitamente nos jobs que deseja acompanhar
/// (<see cref="SubscribeToJob"/>) — usamos grupos no formato <c>"job:{id}"</c>.
/// </summary>
/// <remarks>
/// Contrato (ver também <c>docs/API.md</c>):
/// <list type="bullet">
///   <item><description>Cliente → servidor: <c>SubscribeToJob(Guid)</c>, <c>UnsubscribeFromJob(Guid)</c></description></item>
///   <item><description>Servidor → cliente: <c>progress(jobId, percent)</c>, <c>completed(jobId)</c>,
///   <c>failed(jobId, message)</c>, <c>cancelled(jobId)</c></description></item>
/// </list>
/// </remarks>
[Authorize]
public sealed class JobsHub : Hub
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;

    public JobsHub(AppDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    /// <summary>Inscreve a conexão atual nos eventos de um job específico.</summary>
    /// <exception cref="HubException">Se o job não existe ou não pertence ao usuário.</exception>
    public async Task SubscribeToJob(Guid jobId)
    {
        await EnsureOwnership(jobId);
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(jobId));
    }

    public async Task UnsubscribeFromJob(Guid jobId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(jobId));
    }

    internal static string GroupName(Guid jobId) => $"job:{jobId}";

    private async Task EnsureOwnership(Guid jobId)
    {
        var userId = _currentUser.Id ?? throw new HubException("Não autenticado.");
        var exists = await _db.Jobs.AnyAsync(j => j.Id == jobId && j.UserId == userId);
        if (!exists) throw new HubException("Job não encontrado ou sem permissão.");
    }
}
