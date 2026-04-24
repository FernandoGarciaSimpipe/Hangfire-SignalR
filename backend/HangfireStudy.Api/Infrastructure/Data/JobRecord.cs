using System.ComponentModel.DataAnnotations;

namespace HangfireStudy.Api.Infrastructure.Data;

/// <summary>
/// Prioridades suportadas. Cada valor mapeia para uma fila Hangfire de mesmo nome.
/// A ordem de declaração importa: é a ordem em que o worker drena as filas.
/// </summary>
public enum JobPriority
{
    Critical = 0,
    Default = 1,
    Low = 2
}

/// <summary>
/// Estados de negócio de um job. Propositalmente separados do estado interno do
/// Hangfire (Enqueued/Processing/Succeeded/Failed/Deleted) para que a API mantenha
/// um contrato estável mesmo se trocarmos o mecanismo de fila no futuro.
/// </summary>
public enum JobStatus
{
    Queued = 0,
    Processing = 1,
    Completed = 2,
    Failed = 3,
    Cancelled = 4
}

/// <summary>
/// Registro de negócio de um job de geração de relatório.
/// Espelha metadados importantes para a UI (progresso, dono, arquivo gerado)
/// sem depender de consultas ao Hangfire.
/// </summary>
public sealed class JobRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>ID retornado por <c>BackgroundJobClient.Create</c>. Usado para cancel/retry.</summary>
    [Required, MaxLength(50)]
    public string HangfireJobId { get; set; } = string.Empty;

    public Guid UserId { get; set; }
    public User? User { get; set; }

    public JobPriority Priority { get; set; }
    public JobStatus Status { get; set; } = JobStatus.Queued;

    /// <summary>Número de linhas a gerar. Entrada "parametrizável" do processamento.</summary>
    public int Rows { get; set; }

    /// <summary>Progresso 0–100. Atualizado pelo worker e notificado via SignalR.</summary>
    public int Progress { get; set; }

    /// <summary>Caminho relativo do .xlsx gerado (dentro do <see cref="Storage.IFileStorage"/>).</summary>
    [MaxLength(300)]
    public string? FilePath { get; set; }

    [MaxLength(1000)]
    public string? ErrorMessage { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
