# Arquitetura

Este documento descreve **o porquê** das escolhas técnicas do projeto. Para o "como" consulte [`backend/README.md`](../backend/README.md) e [`frontend/README.md`](../frontend/README.md).

## Sumário

- [Visão geral](#visão-geral)
- [Fluxo completo](#fluxo-completo)
- [Comparativo: RabbitMQ vs Hangfire + SignalR](#comparativo-rabbitmq-vs-hangfire--signalr)
- [Mecânica de priorização](#mecânica-de-priorização)
- [Estratégia de cancelamento](#estratégia-de-cancelamento)
- [Estratégia de retry](#estratégia-de-retry)
- [Camadas do backend](#camadas-do-backend)
- [Segurança](#segurança)

## Visão geral

```mermaid
flowchart LR
    React[React SPA] -->|"REST (JWT)"| Api[ASP.NET Core API]
    React <-->|WebSocket| Hub[SignalR JobsHub]
    Api -->|Enqueue| HF[Hangfire Server]
    HF -->|Executa| Worker[ReportProcessingJob]
    Worker -->|Progresso| Hub
    Worker -->|Gera xlsx| Storage[Pasta local /storage]
    Api <-->|EF Core| DB[("SQLite app.db")]
    HF <-->|Hangfire.Storage.SQLite| HFDB[("SQLite hangfire.db")]
```

**Três peças centrais**:

1. **API REST** (controllers em `Features/*/`): recebe comandos do usuário e grava metadados no `app.db`.
2. **Hangfire Server**: hospedado **dentro do mesmo processo** da API (`AddHangfireServer`). Lê a fila do `hangfire.db` e executa os workers.
3. **SignalR Hub**: entrega progresso em tempo real ao navegador, por grupo `"job:{id}"`.

## Fluxo completo

```mermaid
sequenceDiagram
    autonumber
    actor U as Usuário
    participant W as React SPA
    participant A as API (Controller)
    participant S as JobsService
    participant D as AppDb (SQLite)
    participant H as Hangfire
    participant J as ReportProcessingJob
    participant R as SignalR JobsHub
    participant F as FileStorage

    U->>W: Preenche form + submit
    W->>A: POST /api/jobs (JWT)
    A->>S: EnqueueAsync(dto)
    S->>D: INSERT JobRecord (Queued)
    S->>H: Create<ReportProcessingJob>(EnqueuedState(queue))
    H-->>S: hangfireJobId
    S->>D: UPDATE JobRecord SET HangfireJobId
    S-->>A: JobDto
    A-->>W: 200 JobDto

    W->>R: connect + SubscribeToJob(id)
    H->>J: Executa worker (em thread do server)
    J->>D: UPDATE Status=Processing
    J->>R: started(id)
    loop A cada ~5%
        J->>D: UPDATE Progress
        J->>R: progress(id, pct)
    end
    J->>F: Save .xlsx
    J->>D: UPDATE Status=Completed, FilePath
    J->>R: completed(id)
    R-->>W: completed
    W->>A: GET /api/jobs/{id}/download
    A->>F: Open stream
    A-->>W: xlsx (download)
```

## Comparativo: RabbitMQ vs Hangfire + SignalR

| Aspecto | RabbitMQ (arquitetura anterior) | Hangfire + SignalR (esta) |
|---|---|---|
| **Responsabilidade da fila** | Broker externo, dedicado | Embutido no processo da API, via storage (SQL/SQLite) |
| **Infra necessária** | +1 container/serviço (Erlang) | Apenas um DB (SQLite neste projeto) |
| **Priorização** | Múltiplas queues ou `x-max-priority` | Várias queues nomeadas; worker escuta em ordem |
| **Retentativa** | DLX + exchange manual | `[AutomaticRetry]` nativo com backoff |
| **Dashboard** | Plugin do Rabbit (management UI) | `/hangfire` nativo, mostra jobs, trends, falhas |
| **Progresso ao cliente** | Exigia canal paralelo (SignalR, SSE, polling) | SignalR integrado; progresso emitido do próprio worker |
| **Persistência do job** | Só o payload; estado vive no consumidor | Todo o ciclo de vida persistido (queued → processing → succeeded / failed / deleted) |
| **Scale-out** | Múltiplos consumidores fácil, horizontal | Múltiplos servers Hangfire apontando pro mesmo storage; distribuição automática |
| **Custo operacional** | Monitorar broker + consumidores | Monitorar DB + API |

**Quando cada um brilha**:

- **RabbitMQ**: routing complexo (topic exchanges, fanout), comunicação entre serviços distintos, throughput muito alto.
- **Hangfire + SignalR**: processamento em background da mesma aplicação, com UI precisando de feedback. É o nosso caso.

## Mecânica de priorização

Hangfire implementa prioridade por **ordem das queues configuradas no server**:

```csharp
builder.Services.AddHangfireServer(opt =>
{
    opt.Queues = new[] { "critical", "default", "low" };
});
```

**Contrato**: o worker sempre tenta pegar trabalho da primeira queue antes de ir para a próxima. Se houver qualquer job em `critical`, `default` e `low` esperam. Enfileirar numa queue específica:

```csharp
backgroundJobs.Create<ReportProcessingJob>(
    j => j.ExecuteAsync(id, JobCancellationToken.Null),
    new EnqueuedState("critical"));
```

**Pegadinha**: priorização é por **ordem**, não por peso. Não tem como dizer "processe 2 `low` a cada 1 `default`". Se precisar disso, separe em múltiplos servers com `WorkerCount` ajustado por queue.

Experimente: [`STUDY_GUIDE.md#experimento-1-priorização`](STUDY_GUIDE.md#experimento-1-priorização).

## Estratégia de cancelamento

Chamar `BackgroundJob.Delete(hangfireJobId)`:

- Se o job ainda está **em fila**: é descartado antes de ser executado.
- Se está **em execução**: o `IJobCancellationToken` passa a lançar `OperationCanceledException` na próxima chamada de `ThrowIfCancellationRequested()`. O worker captura e marca `Cancelled`.

Isso **não** mata uma operação bloqueante (ex.: `Thread.Sleep`). Todo worker deve:
1. Verificar o token periodicamente (dentro de loops).
2. Propagar `CancellationToken` em I/O assíncrono quando possível.

No nosso worker:
```csharp
for (int i = 1; i <= job.Rows; i++) {
    cancellation.ThrowIfCancellationRequested();
    // ... trabalho ...
}
```

## Estratégia de retry

Via atributo:
```csharp
[AutomaticRetry(Attempts = 3, DelaysInSeconds = new[] { 10, 30, 60 })]
public async Task ExecuteAsync(Guid id, IJobCancellationToken ct) { ... }
```

Requisitos para retry ser seguro:

1. **Idempotência**: rodar o job duas vezes deve produzir o mesmo resultado. Garantimos isso recarregando o `JobRecord` do banco a cada tentativa.
2. **Limpeza de efeitos parciais**: no retry, os dados do `JobRecord` são reiniciados (`Progress=0`, etc.).
3. **Distinguir falha de cancelamento**: capturamos `OperationCanceledException` em bloco separado e **não** propagamos, para que Hangfire não retente um cancel explícito.

## Camadas do backend

Apenas duas camadas + "common":

```
Features/      → casos de uso (HTTP + serviços)
Infrastructure/→ detalhes técnicos (EF, Hangfire, SignalR, Auth, Storage)
Common/        → cross-cutting (exceções, middleware)
```

A regra simples: `Features/` pode depender de `Infrastructure/`; o contrário nunca. Isso mantém o desenho limpo sem exigir uma estrutura N-camadas clássica. Detalhes da decisão em [`adr/0003-single-project-por-feature.md`](adr/0003-single-project-por-feature.md).

## Segurança

- **JWT simétrico (HS256)**. A chave mora em `appsettings` (dev) ou variável de ambiente `Jwt__Key` (prod). Chave < 32 chars faz o boot falhar cedo, por segurança.
- **SignalR** valida o mesmo JWT. Como WebSocket não carrega headers customizados de forma uniforme, o token vem em `?access_token=...` — aceitamos **apenas** quando o path começa com `/hubs`.
- **Ownership**: todo endpoint que recebe `jobId` checa `job.UserId == currentUser.Id` (admin tem override). O hub faz a mesma checagem em `SubscribeToJob`.
- **Dashboard Hangfire** aberto em Development para estudo; em Production exige role `admin`.
- **Senhas** com BCrypt (work factor 11) via `BCrypt.Net-Next`.
- **Problemas a cuidar fora do escopo**: rate limiting, refresh tokens, CSRF em endpoints cookie-based (aqui é só JWT, então não se aplica).
