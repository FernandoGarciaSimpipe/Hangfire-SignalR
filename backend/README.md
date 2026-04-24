# Backend — HangfireStudy.Api

Projeto único ASP.NET Core organizado por **features** e **infrastructure**. Esta doc foca no "como mexer": estrutura, decisões e receitas do dia a dia.

## Sumário

- [Estrutura de pastas](#estrutura-de-pastas)
- [Decisões de arquitetura](#decisões-de-arquitetura)
- [Fluxo de uma requisição](#fluxo-de-uma-requisição)
- [Como adicionar um novo job](#como-adicionar-um-novo-job)
- [Migrations (EF Core)](#migrations-ef-core)
- [Executar e debugar](#executar-e-debugar)
- [Troubleshooting](#troubleshooting)

## Estrutura de pastas

```
HangfireStudy.Api/
├── Program.cs                          # Composition root: DI, pipeline, Hangfire, SignalR
├── appsettings.json                    # Config default
├── Features/                           # Casos de uso (camada fina de UI/aplicação)
│   ├── Auth/
│   │   ├── AuthController.cs           # POST /api/auth/{login,register}
│   │   ├── AuthService.cs              # regras de negócio
│   │   └── AuthDtos.cs
│   ├── Jobs/
│   │   ├── JobsController.cs           # /api/jobs/*
│   │   ├── JobsService.cs              # orquestra Hangfire + EF
│   │   └── JobsDtos.cs
│   ├── Processing/
│   │   └── ReportProcessingJob.cs      # worker invocado pelo Hangfire
│   └── Reports/
│       └── ReportGenerator.cs          # geração de .xlsx com ClosedXML
├── Infrastructure/                     # Detalhes técnicos (nunca importam de Features)
│   ├── Auth/
│   │   ├── CurrentUser.cs              # fachada sobre ClaimsPrincipal
│   │   ├── JwtOptions.cs / JwtTokenService.cs
│   │   └── IPasswordHasher.cs (BCrypt)
│   ├── Data/
│   │   ├── AppDbContext.cs             # DbContext de negócio
│   │   ├── User.cs / JobRecord.cs
│   │   └── DatabaseSeeder.cs           # usuário admin@local
│   ├── Hangfire/
│   │   └── AdminDashboardAuthFilter.cs
│   ├── SignalR/
│   │   ├── JobsHub.cs                  # hub [Authorize]
│   │   └── IJobsNotifier.cs            # fachada usada pelo worker
│   └── Storage/
│       └── IFileStorage.cs             # disco local; trocável por S3/Blob
└── Common/
    ├── ApiException.cs                 # ApiException + subclasses semânticas
    └── ExceptionHandlingMiddleware.cs  # converte exceções em ProblemDetails
```

**Regra de dependência**: `Features/` pode depender de `Infrastructure/` e `Common/`. Infraestrutura **não** deve importar de Features.

## Decisões de arquitetura

- **Single-project por feature** em vez de Clean Architecture com 4 camadas: para um estudo enxuto isso reduz ruído sem sacrificar separação de responsabilidades. Ver [`docs/adr/0003-single-project-por-feature.md`](../docs/adr/0003-single-project-por-feature.md).
- **SQLite dois arquivos**: `app.db` (negócio) e `hangfire.db` (filas). Separar evita que migrações nossas afetem o Hangfire. Ver [`docs/adr/0002-sqlite-storage-unico.md`](../docs/adr/0002-sqlite-storage-unico.md).
- **JobRecord separado do estado Hangfire**: temos um modelo de negócio próprio (status, progresso, dono, arquivo). Se trocarmos Hangfire por outra coisa amanhã, a API pública não muda.
- **Result/Problem details**: exceções específicas (`NotFoundException`, `ConflictException`, etc.) são capturadas pelo middleware e viram `application/problem+json`. Controllers ficam livres de try/catch.
- **Fachada de notificação** (`IJobsNotifier`): o worker não conhece `IHubContext<JobsHub>`, só a interface. Facilita testar e trocar transporte.
- **XML docs gerados** alimentam o Swagger (`<GenerateDocumentationFile>true</GenerateDocumentationFile>`).

## Fluxo de uma requisição

### POST /api/jobs (enfileirar)

```mermaid
sequenceDiagram
    participant UI as React
    participant API as JobsController
    participant Svc as JobsService
    participant DB as AppDbContext
    participant HF as Hangfire

    UI->>API: POST /api/jobs {priority, rows}
    API->>Svc: EnqueueAsync
    Svc->>DB: INSERT JobRecord (Queued)
    Svc->>HF: Create<ReportProcessingJob>(EnqueuedState(queue))
    HF-->>Svc: hangfireJobId
    Svc->>DB: UPDATE JobRecord SET HangfireJobId
    Svc-->>API: JobDto
    API-->>UI: 200 JobDto
```

Depois o worker roda em background, reporta progresso via `IJobsNotifier` → `JobsHub` → cliente SignalR.

## Como adicionar um novo job

1. **Crie o worker** em `Features/<area>/SeuJob.cs`:
   ```csharp
   public sealed class SeuJob
   {
       private readonly AppDbContext _db;
       public SeuJob(AppDbContext db) => _db = db;

       [AutomaticRetry(Attempts = 3)]
       public async Task ExecuteAsync(Guid recordId, IJobCancellationToken ct)
       {
           // ...
       }
   }
   ```

2. **Registre no DI** em `Program.cs`:
   ```csharp
   builder.Services.AddScoped<SeuJob>();
   ```

3. **Exponha um endpoint** que enfileira:
   ```csharp
   _backgroundJobs.Create<SeuJob>(
       j => j.ExecuteAsync(recordId, JobCancellationToken.Null),
       new EnqueuedState("default"));
   ```

4. **(Opcional) Notifique progresso** injetando `IJobsNotifier` e chamando `ProgressAsync`.

## Migrations (EF Core)

Este projeto usa `EnsureCreated` por simplicidade — no primeiro startup o schema é criado em `app.db`. Quando quiser migrar para migrations "de verdade":

```bash
cd backend/HangfireStudy.Api
dotnet tool install --global dotnet-ef
dotnet ef migrations add NomeDaMigration
dotnet ef database update
```

E troque `DatabaseSeeder.SeedAsync` para chamar `db.Database.MigrateAsync()` em vez de `EnsureCreatedAsync`.

## Executar e debugar

- **Rodar**: `dotnet run` (porta 5080, Swagger em `/swagger`)
- **Watch com reload**: `dotnet watch`
- **Build**: `dotnet build`

## Troubleshooting

| Problema | Causa provável | Solução |
|---|---|---|
| `JWT Key precisa ter pelo menos 32 caracteres` | `Jwt:Key` curto | Defina uma string com 32+ chars em `appsettings` ou `JWT_KEY` (Docker) |
| Porta 5080 ocupada | Outro processo usando a porta | Altere em `Properties/launchSettings.json` ou mate o processo |
| Hangfire Dashboard 403 em prod | Filtro exige role `admin` | Loge como admin ou ajuste `AdminDashboardAuthFilter` |
| Arquivo `.xlsx` não baixa | Job não concluído | Verifique status no dashboard; o endpoint devolve 409 se indisponível |
| `app.db is locked` | Mais de um processo escrevendo | Pare todas as instâncias; o SQLite é single-writer |

Mais soluções em [`docs/TROUBLESHOOTING.md`](../docs/TROUBLESHOOTING.md).
