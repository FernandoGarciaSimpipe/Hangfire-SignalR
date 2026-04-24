# Guia de Estudo

Este projeto foi desenhado para ser **usado interativamente** enquanto você aprende Hangfire + SignalR. O roteiro abaixo propõe 4 experimentos e exercícios para aprofundar.

## Preparação

1. Suba tudo: `docker compose up --build` (ou rode backend e frontend manualmente).
2. Abra 3 abas:
   - **App**: <http://localhost:5173>
   - **Hangfire Dashboard**: <http://localhost:5080/hangfire>
   - **Swagger**: <http://localhost:5080/swagger>
3. Faça login como `admin@local / Admin#123`.

## Experimento 1: Priorização

**Objetivo**: observar que `critical` sempre roda antes de `default` e `low`.

**Passos**:

1. No frontend, enfileire rapidamente **5 jobs** com `Low` e `rows=1000` (clique 5 vezes).
2. Enquanto o primeiro ainda está processando, enfileire **1 job** `Critical` com `rows=200`.
3. No **Hangfire Dashboard → Queues**, veja as 3 filas (`critical`, `default`, `low`) e quantos jobs há em cada.
4. Observe:
   - O job `Critical` pula a fila e é executado assim que um worker libera.
   - Só depois que `critical` está vazia, o worker volta para `low`.

**Pontos do código** para estudar:
- [`backend/HangfireStudy.Api/Program.cs`](../backend/HangfireStudy.Api/Program.cs): `opt.Queues = new[] { "critical", "default", "low" };`
- [`Features/Jobs/JobsService.cs`](../backend/HangfireStudy.Api/Features/Jobs/JobsService.cs): método `QueueNameFor` e uso de `EnqueuedState`.

## Experimento 2: Cancelamento no meio do processamento

**Objetivo**: ver o `IJobCancellationToken` funcionando.

**Passos**:

1. Enfileire 1 job `Default` com `rows=2000`.
2. Assim que o progresso passar de 20%, clique em **Cancelar**.
3. Observe:
   - O progresso para.
   - Status vai para `Cancelled`.
   - Dashboard mostra o job em "Deleted".

**Pontos do código**:
- [`Features/Processing/ReportProcessingJob.cs`](../backend/HangfireStudy.Api/Features/Processing/ReportProcessingJob.cs): `cancellation.ThrowIfCancellationRequested()` dentro do loop.
- [`Features/Jobs/JobsService.cs`](../backend/HangfireStudy.Api/Features/Jobs/JobsService.cs): `CancelAsync` chama `BackgroundJob.Delete`.

**Exercício**: tente cancelar um job que acabou de ser enfileirado (antes de virar `Processing`). O que acontece? Olhe o tratamento em `CancelAsync`.

## Experimento 3: Forçar falha e retry automático

**Objetivo**: ver `[AutomaticRetry]` tentando de novo com backoff.

**Passos**:

1. Edite [`ReportProcessingJob.cs`](../backend/HangfireStudy.Api/Features/Processing/ReportProcessingJob.cs), dentro do loop adicione:
   ```csharp
   if (i == 10 && job.Progress < 10) // falha só na primeira tentativa
       throw new Exception("Falha forçada para estudo.");
   ```
   Dica: use `new Random().Next(0, 100) < 50` para falhar aleatoriamente.
2. `dotnet run` de novo e enfileire 1 job `Default` com `rows=50`.
3. No Dashboard, veja a aba **Failed** → abra o job e note:
   - Lista de tentativas (1/3, 2/3, 3/3).
   - Delay entre tentativas (10s, 30s, 60s — conforme nossa config).
4. Se você deixou a falha condicional na primeira tentativa, o retry 2/3 consegue finalizar com `Succeeded`.

**Pontos do código**:
- `[AutomaticRetry(Attempts = 3, DelaysInSeconds = new[] { 10, 30, 60 })]` no worker.
- Bloco `catch (Exception ex)` no worker marca `Failed` antes de relançar para o Hangfire retentar.

**Exercício**: implemente uma **dead-letter list** — jobs que falharam 3 vezes ganham um status especial (`PermanentlyFailed`) e aparecem numa aba diferente da UI.

## Experimento 4: Resiliência — matar a API no meio

**Objetivo**: ver que jobs sobrevivem a reinicializações.

**Passos**:

1. Enfileire 3 jobs `Default` com `rows=3000` (cada um demora ~2 minutos).
2. Enquanto estão processando, **`Ctrl+C` na API**.
3. Aguarde 10 segundos, suba de novo (`dotnet run`).
4. Observe:
   - Jobs em `Processing` voltam para `Enqueued` automaticamente (Hangfire detecta o server "morto").
   - O job continua do início (não há "checkpoint" de progresso no worker — apenas idempotência permite retomar).

**Pontos do código**:
- Hangfire grava em `hangfire.db` o estado de cada job + heartbeat do server. Se o heartbeat para, jobs em processamento voltam para a queue.
- Nosso `ReportProcessingJob` é idempotente: recarrega `JobRecord` por ID, então rodar de novo não duplica dados.

**Exercício**: implemente um **checkpoint de progresso** — salve no `JobRecord` um "cursor" (ex.: "última linha gerada = 1250") e retome dali no retry.

## Exercícios extras

1. **Adicionar uma 4ª prioridade** (`Background`, processada só quando tudo mais está vazio).
2. **Trocar SQLite por PostgreSQL**: adicione `Hangfire.PostgreSql`, `Npgsql.EntityFrameworkCore.PostgreSQL`, um serviço `db` no `docker-compose.yml`. Veja o ADR 0002 para o raciocínio.
3. **Refresh token**: adicione `/api/auth/refresh` e um token secundário de longa duração. Cuidado com armazenamento (cookie HttpOnly vs localStorage).
4. **Dashboard Hangfire em produção**: adicione Basic Auth ou integração com IdentityServer.
5. **Rate limiting** de enqueue (max N jobs por minuto por usuário).
6. **OpenTelemetry**: instrumente traces cruzando API → Hangfire → SignalR.
7. **Testes de integração** com `WebApplicationFactory<Program>` para cobrir o fluxo completo (criar → observar evento SignalR → baixar arquivo).

## Próximos passos (fora do escopo deste repo)

- Deploy em Azure App Service / AWS ECS (substituir SQLite por serviço gerenciado).
- Escalar horizontalmente: vários processos da API compartilhando o mesmo `hangfire.db` (ou PostgreSQL). Cuidado: SignalR precisa de um **backplane** (Redis ou Azure SignalR Service) para broadcast entre instâncias.
- CI/CD com GitHub Actions.

## Referências

- [Hangfire docs](https://docs.hangfire.io/) — capítulos sobre Background Methods, Processing Jobs, Extensibility.
- [SignalR docs](https://learn.microsoft.com/aspnet/core/signalr/introduction)
- [Hangfire.Storage.SQLite](https://github.com/raisedapp/Hangfire.Storage.SQLite)
- [ClosedXML](https://github.com/ClosedXML/ClosedXML)
