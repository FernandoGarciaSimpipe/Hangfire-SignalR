using System.ComponentModel.DataAnnotations;
using HangfireStudy.Api.Infrastructure.Data;

namespace HangfireStudy.Api.Features.Jobs;

/// <summary>Entrada para enfileirar um job.</summary>
public sealed record EnqueueJobDto(
    [Required] JobPriority Priority,
    [Range(1, 50_000)] int Rows);

/// <summary>Representação pública de um job.</summary>
public sealed record JobDto(
    Guid Id,
    JobPriority Priority,
    JobStatus Status,
    int Rows,
    int Progress,
    string? ErrorMessage,
    bool HasFile,
    DateTime CreatedAt,
    DateTime? StartedAt,
    DateTime? CompletedAt)
{
    public static JobDto FromEntity(JobRecord j) => new(
        j.Id, j.Priority, j.Status, j.Rows, j.Progress, j.ErrorMessage,
        HasFile: !string.IsNullOrEmpty(j.FilePath),
        j.CreatedAt, j.StartedAt, j.CompletedAt);
}
