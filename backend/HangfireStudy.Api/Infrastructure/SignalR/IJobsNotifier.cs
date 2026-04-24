using Microsoft.AspNetCore.SignalR;

namespace HangfireStudy.Api.Infrastructure.SignalR;

/// <summary>
/// Fachada usada pelo worker (ReportProcessingJob) para empurrar eventos aos clientes.
/// Mantém a chamada ao SignalR desacoplada do Hub concreto.
/// </summary>
public interface IJobsNotifier
{
    Task ProgressAsync(Guid jobId, int percent, CancellationToken ct = default);
    Task CompletedAsync(Guid jobId, CancellationToken ct = default);
    Task FailedAsync(Guid jobId, string message, CancellationToken ct = default);
    Task CancelledAsync(Guid jobId, CancellationToken ct = default);
    Task StartedAsync(Guid jobId, CancellationToken ct = default);
}

public sealed class JobsNotifier : IJobsNotifier
{
    private readonly IHubContext<JobsHub> _hub;

    public JobsNotifier(IHubContext<JobsHub> hub) => _hub = hub;

    public Task StartedAsync(Guid jobId, CancellationToken ct = default) =>
        _hub.Clients.Group(JobsHub.GroupName(jobId)).SendAsync("started", jobId, ct);

    public Task ProgressAsync(Guid jobId, int percent, CancellationToken ct = default) =>
        _hub.Clients.Group(JobsHub.GroupName(jobId)).SendAsync("progress", jobId, percent, ct);

    public Task CompletedAsync(Guid jobId, CancellationToken ct = default) =>
        _hub.Clients.Group(JobsHub.GroupName(jobId)).SendAsync("completed", jobId, ct);

    public Task FailedAsync(Guid jobId, string message, CancellationToken ct = default) =>
        _hub.Clients.Group(JobsHub.GroupName(jobId)).SendAsync("failed", jobId, message, ct);

    public Task CancelledAsync(Guid jobId, CancellationToken ct = default) =>
        _hub.Clients.Group(JobsHub.GroupName(jobId)).SendAsync("cancelled", jobId, ct);
}
