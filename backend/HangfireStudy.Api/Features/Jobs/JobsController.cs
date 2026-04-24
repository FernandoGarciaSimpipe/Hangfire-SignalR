using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HangfireStudy.Api.Features.Jobs;

/// <summary>
/// Endpoints de gestão de jobs de processamento.
/// Todos exigem autenticação JWT (<c>Authorization: Bearer ...</c>).
/// </summary>
[ApiController]
[Authorize]
[Route("api/jobs")]
[Produces("application/json")]
public sealed class JobsController : ControllerBase
{
    private readonly JobsService _service;

    public JobsController(JobsService service) => _service = service;

    /// <summary>Cria um novo job com a prioridade informada.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(JobDto), StatusCodes.Status200OK)]
    public Task<JobDto> Enqueue([FromBody] EnqueueJobDto dto, CancellationToken ct) =>
        _service.EnqueueAsync(dto, ct);

    /// <summary>Lista os jobs do usuário autenticado (mais recentes primeiro, até 100).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<JobDto>), StatusCodes.Status200OK)]
    public Task<IReadOnlyList<JobDto>> List(CancellationToken ct) =>
        _service.ListAsync(ct);

    /// <summary>Retorna detalhes de um job.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(JobDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public Task<JobDto> Get(Guid id, CancellationToken ct) =>
        _service.GetAsync(id, ct);

    /// <summary>Cancela um job em fila ou em processamento.</summary>
    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType(typeof(JobDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<JobDto> Cancel(Guid id, CancellationToken ct) =>
        _service.CancelAsync(id, ct);

    /// <summary>Reenfileira um job falho ou cancelado.</summary>
    [HttpPost("{id:guid}/retry")]
    [ProducesResponseType(typeof(JobDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<JobDto> Retry(Guid id, CancellationToken ct) =>
        _service.RetryAsync(id, ct);

    /// <summary>Baixa a planilha gerada por um job concluído.</summary>
    [HttpGet("{id:guid}/download")]
    [ProducesResponseType(typeof(FileStreamResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Download(Guid id, CancellationToken ct)
    {
        var (stream, fileName) = await _service.DownloadAsync(id, ct);
        return File(stream,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            fileDownloadName: fileName);
    }
}
