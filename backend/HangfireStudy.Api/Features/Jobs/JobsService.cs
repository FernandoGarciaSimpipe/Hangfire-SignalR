using HangfireStudy.Api.Common;
using HangfireStudy.Api.Features.Processing;
using HangfireStudy.Api.Infrastructure.Auth;
using HangfireStudy.Api.Infrastructure.Data;
using HangfireStudy.Api.Infrastructure.Storage;
using Hangfire;
using Hangfire.States;
using Microsoft.EntityFrameworkCore;

namespace HangfireStudy.Api.Features.Jobs;

/// <summary>
/// Orquestra criação, consulta, cancelamento e retry de jobs.
/// Concentra a interação com o Hangfire num único ponto para facilitar testes/substituição.
/// </summary>
public sealed class JobsService
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IBackgroundJobClient _backgroundJobs;
    private readonly IFileStorage _storage;

    public JobsService(
        AppDbContext db,
        ICurrentUser currentUser,
        IBackgroundJobClient backgroundJobs,
        IFileStorage storage)
    {
        _db = db;
        _currentUser = currentUser;
        _backgroundJobs = backgroundJobs;
        _storage = storage;
    }

    /// <summary>Enfileira um job respeitando a prioridade escolhida.</summary>
    public async Task<JobDto> EnqueueAsync(EnqueueJobDto dto, CancellationToken ct)
    {
        var userId = RequireUser();

        var record = new JobRecord
        {
            UserId = userId,
            Priority = dto.Priority,
            Rows = dto.Rows,
            Status = JobStatus.Queued
        };
        _db.Jobs.Add(record);
        await _db.SaveChangesAsync(ct);

        // Hangfire exige que a fila exista em minúsculas; mapeamos o enum.
        var queue = QueueNameFor(dto.Priority);
        var hangfireId = _backgroundJobs.Create<ReportProcessingJob>(
            j => j.ExecuteAsync(record.Id, JobCancellationToken.Null),
            new EnqueuedState(queue));

        record.HangfireJobId = hangfireId;
        await _db.SaveChangesAsync(ct);

        return JobDto.FromEntity(record);
    }

    public async Task<IReadOnlyList<JobDto>> ListAsync(CancellationToken ct)
    {
        var userId = RequireUser();
        var jobs = await _db.Jobs
            .AsNoTracking()
            .Where(j => j.UserId == userId)
            .OrderByDescending(j => j.CreatedAt)
            .Take(100)
            .ToListAsync(ct);
        return jobs.Select(JobDto.FromEntity).ToList();
    }

    public async Task<JobDto> GetAsync(Guid id, CancellationToken ct)
    {
        var job = await LoadOwnedAsync(id, ct);
        return JobDto.FromEntity(job);
    }

    /// <summary>
    /// Cancela um job. Se estiver processando, Hangfire dispara
    /// <see cref="OperationCanceledException"/> na próxima checagem do token.
    /// </summary>
    public async Task<JobDto> CancelAsync(Guid id, CancellationToken ct)
    {
        var job = await LoadOwnedAsync(id, ct);

        if (job.Status is JobStatus.Completed or JobStatus.Cancelled or JobStatus.Failed)
            throw new ConflictException("Job não pode ser cancelado no estado atual.");

        // Delete = transição para "Deleted" no Hangfire; o job em execução verá o cancel token.
        _backgroundJobs.Delete(job.HangfireJobId);

        // Atualização otimista — o worker também atualiza quando processa o cancel.
        if (job.Status == JobStatus.Queued)
        {
            job.Status = JobStatus.Cancelled;
            job.CompletedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
        }

        return JobDto.FromEntity(job);
    }

    /// <summary>Reenfileira um job que falhou.</summary>
    public async Task<JobDto> RetryAsync(Guid id, CancellationToken ct)
    {
        var job = await LoadOwnedAsync(id, ct);

        if (job.Status is not (JobStatus.Failed or JobStatus.Cancelled))
            throw new ConflictException("Só jobs falhos ou cancelados podem ser reenfileirados.");

        job.Status = JobStatus.Queued;
        job.Progress = 0;
        job.ErrorMessage = null;
        job.StartedAt = null;
        job.CompletedAt = null;
        job.FilePath = null;
        await _db.SaveChangesAsync(ct);

        var hangfireId = _backgroundJobs.Create<ReportProcessingJob>(
            j => j.ExecuteAsync(job.Id, JobCancellationToken.Null),
            new EnqueuedState(QueueNameFor(job.Priority)));

        job.HangfireJobId = hangfireId;
        await _db.SaveChangesAsync(ct);

        return JobDto.FromEntity(job);
    }

    /// <summary>Abre o arquivo .xlsx gerado.</summary>
    /// <exception cref="ConflictException">Se o job ainda não concluiu.</exception>
    public async Task<(Stream stream, string fileName)> DownloadAsync(Guid id, CancellationToken ct)
    {
        var job = await LoadOwnedAsync(id, ct);

        if (job.Status != JobStatus.Completed || string.IsNullOrEmpty(job.FilePath))
            throw new ConflictException("Arquivo indisponível: job não concluído.");

        var stream = await _storage.OpenAsync(job.FilePath, ct);
        return (stream, $"report_{job.Id}.xlsx");
    }

    // --- helpers ---

    private Guid RequireUser() =>
        _currentUser.Id ?? throw new UnauthorizedException("Não autenticado.");

    private async Task<JobRecord> LoadOwnedAsync(Guid id, CancellationToken ct)
    {
        var userId = RequireUser();
        var job = await _db.Jobs.FirstOrDefaultAsync(j => j.Id == id, ct)
                  ?? throw new NotFoundException("Job não encontrado.");
        if (job.UserId != userId && !_currentUser.IsAdmin)
            throw new ForbiddenException("Job não pertence ao usuário.");
        return job;
    }

    /// <summary>Mapeia a prioridade para o nome de fila configurado no worker.</summary>
    public static string QueueNameFor(JobPriority p) => p switch
    {
        JobPriority.Critical => "critical",
        JobPriority.Default => "default",
        JobPriority.Low => "low",
        _ => "default"
    };
}
