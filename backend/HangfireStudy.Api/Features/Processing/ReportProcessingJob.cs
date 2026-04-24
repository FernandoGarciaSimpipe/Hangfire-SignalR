using HangfireStudy.Api.Features.Reports;
using HangfireStudy.Api.Infrastructure.Data;
using HangfireStudy.Api.Infrastructure.SignalR;
using HangfireStudy.Api.Infrastructure.Storage;
using Hangfire;
using Microsoft.EntityFrameworkCore;

namespace HangfireStudy.Api.Features.Processing;

/// <summary>
/// Worker que simula um processamento pesado e emite progresso em tempo real.
/// É invocado pelo Hangfire via <c>BackgroundJobClient.Create</c>.
/// </summary>
/// <remarks>
/// Boas práticas aplicadas aqui:
/// <list type="bullet">
///   <item><description><see cref="AutomaticRetryAttribute"/> dá 3 tentativas com backoff;</description></item>
///   <item><description><see cref="IJobCancellationToken"/> permite cancelar via Hangfire sem
///   deixar o worker "órfão" após um <c>BackgroundJob.Delete</c>;</description></item>
///   <item><description>idempotência: recarregamos o <see cref="JobRecord"/> por ID em toda execução,
///   então retries não duplicam efeitos colaterais;</description></item>
///   <item><description>notificações via <see cref="IJobsNotifier"/> são best-effort — falhas ali
///   não devem quebrar o job (envelopadas em try/catch).</description></item>
/// </list>
/// </remarks>
public sealed class ReportProcessingJob
{
    private readonly AppDbContext _db;
    private readonly IJobsNotifier _notifier;
    private readonly IFileStorage _storage;
    private readonly ReportGenerator _generator;
    private readonly ILogger<ReportProcessingJob> _logger;

    public ReportProcessingJob(
        AppDbContext db,
        IJobsNotifier notifier,
        IFileStorage storage,
        ReportGenerator generator,
        ILogger<ReportProcessingJob> logger)
    {
        _db = db;
        _notifier = notifier;
        _storage = storage;
        _generator = generator;
        _logger = logger;
    }

    /// <summary>
    /// Executa o processamento. Os parâmetros são serializados pelo Hangfire,
    /// então mantemos só um <see cref="Guid"/> — o restante vem do banco.
    /// </summary>
    [AutomaticRetry(Attempts = 3, DelaysInSeconds = new[] { 10, 30, 60 })]
    public async Task ExecuteAsync(Guid jobRecordId, IJobCancellationToken cancellation)
    {
        var job = await _db.Jobs.FirstOrDefaultAsync(j => j.Id == jobRecordId)
                  ?? throw new InvalidOperationException($"JobRecord {jobRecordId} não encontrado.");

        try
        {
            await MarkStartedAsync(job);

            var rows = new List<ReportRow>(job.Rows);
            var rng = new Random(job.Id.GetHashCode());

            for (int i = 1; i <= job.Rows; i++)
            {
                cancellation.ThrowIfCancellationRequested();

                rows.Add(new ReportRow(
                    Id: i,
                    Name: $"Item {i:D5}",
                    Value: Math.Round((decimal)(rng.NextDouble() * 1000), 2),
                    CreatedAt: DateTime.UtcNow));

                // Simula custo de processamento por linha.
                await Task.Delay(TimeSpan.FromMilliseconds(40), CancellationToken.None);

                await UpdateProgressIfChangedAsync(job, i);
            }

            using var file = _generator.Generate(rows);
            var path = await _storage.SaveAsync($"report_{job.Id}.xlsx", file);

            job.FilePath = path;
            job.Status = JobStatus.Completed;
            job.Progress = 100;
            job.CompletedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            await SafeNotify(() => _notifier.CompletedAsync(job.Id));
        }
        catch (OperationCanceledException)
        {
            // Cancelamento explícito. Não propagar para que Hangfire não retente.
            job.Status = JobStatus.Cancelled;
            job.CompletedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            await SafeNotify(() => _notifier.CancelledAsync(job.Id));
            _logger.LogInformation("Job {JobId} cancelado.", job.Id);
        }
        catch (Exception ex)
        {
            job.Status = JobStatus.Failed;
            job.ErrorMessage = ex.Message;
            job.CompletedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            await SafeNotify(() => _notifier.FailedAsync(job.Id, ex.Message));
            throw; // re-lança para o Hangfire aplicar AutomaticRetry
        }
    }

    private async Task MarkStartedAsync(JobRecord job)
    {
        if (job.Status == JobStatus.Processing) return; // idempotência em retry
        job.Status = JobStatus.Processing;
        job.StartedAt ??= DateTime.UtcNow;
        job.Progress = 0;
        await _db.SaveChangesAsync();
        await SafeNotify(() => _notifier.StartedAsync(job.Id));
    }

    private async Task UpdateProgressIfChangedAsync(JobRecord job, int current)
    {
        var pct = (int)Math.Floor(current * 100.0 / Math.Max(job.Rows, 1));
        if (pct <= job.Progress) return;
        if (pct - job.Progress < 5 && pct < 100) return; // reduz churn de DB/SignalR

        job.Progress = pct;
        await _db.SaveChangesAsync();
        await SafeNotify(() => _notifier.ProgressAsync(job.Id, pct));
    }

    private async Task SafeNotify(Func<Task> send)
    {
        try { await send(); }
        catch (Exception ex) { _logger.LogWarning(ex, "Falha ao notificar clientes via SignalR."); }
    }
}
