# API — Contratos

Este documento complementa o Swagger (<http://localhost:5080/swagger>), que é a fonte autoritativa para REST.
Aqui concentramos também o **contrato do SignalR**, que o Swagger não cobre.

## Sumário

- [Autenticação](#autenticação)
- [Endpoints REST](#endpoints-rest)
  - [Auth](#auth)
  - [Jobs](#jobs)
- [Hub SignalR `/hubs/jobs`](#hub-signalr-hubsjobs)
- [Formato de erros](#formato-de-erros)

## Autenticação

Todos os endpoints de `/api/jobs/*` exigem `Authorization: Bearer <jwt>`. O JWT é obtido via `/api/auth/login` ou `/api/auth/register`.

Para o **Hub SignalR**, o token vai via query string: `?access_token=<jwt>` (o backend só aceita essa forma em paths que começam com `/hubs`).

## Endpoints REST

### Auth

| Método | Rota | Auth | Body | Resposta |
|---|---|---|---|---|
| POST | `/api/auth/register` | — | `{ "email": string, "password": string(≥6) }` | `200 AuthResponse` / `409` se e-mail já existe |
| POST | `/api/auth/login` | — | `{ "email": string, "password": string }` | `200 AuthResponse` / `401` se credenciais inválidas |

`AuthResponse`:
```json
{
  "token": "eyJhbGciOi...",
  "expiresAt": "2026-04-20T22:00:00Z",
  "email": "admin@local",
  "role": "admin"
}
```

### Jobs

Todos abaixo exigem `Authorization: Bearer <jwt>`.

| Método | Rota | Body | Resposta | Notas |
|---|---|---|---|---|
| POST | `/api/jobs` | `EnqueueJobDto` | `200 JobDto` | Cria e enfileira |
| GET | `/api/jobs` | — | `200 JobDto[]` | Até 100 jobs do usuário, mais recentes primeiro |
| GET | `/api/jobs/{id}` | — | `200 JobDto` / `404` / `403` | Precisa ser dono |
| POST | `/api/jobs/{id}/cancel` | — | `200 JobDto` / `409` | Só se `Queued` ou `Processing` |
| POST | `/api/jobs/{id}/retry` | — | `200 JobDto` / `409` | Só se `Failed` ou `Cancelled` |
| GET | `/api/jobs/{id}/download` | — | `200 xlsx` / `409` | Só se `Completed` |

`EnqueueJobDto`:
```json
{
  "priority": "Critical" | "Default" | "Low",
  "rows": 1..50000
}
```

`JobDto`:
```json
{
  "id": "uuid",
  "priority": "Default",
  "status": "Processing",
  "rows": 500,
  "progress": 42,
  "errorMessage": null,
  "hasFile": false,
  "createdAt": "2026-04-20T14:58:51Z",
  "startedAt": "2026-04-20T14:58:52Z",
  "completedAt": null
}
```

## Hub SignalR `/hubs/jobs`

URL completa: `ws://<host>/hubs/jobs?access_token=<jwt>` (o cliente SignalR monta isso automaticamente via `accessTokenFactory`).

### Cliente → Servidor (invocações)

| Método | Parâmetros | Efeito | Erros |
|---|---|---|---|
| `SubscribeToJob` | `jobId: string` (GUID) | Inscreve a conexão no grupo `"job:{id}"`; validado que o job existe e é do usuário | `HubException` se não autorizado / não encontrado |
| `UnsubscribeFromJob` | `jobId: string` | Remove do grupo | — |

### Servidor → Cliente (eventos)

Enviados apenas para quem se inscreveu no `jobId`:

| Evento | Payload | Quando |
|---|---|---|
| `started` | `(jobId: string)` | Worker começou a processar |
| `progress` | `(jobId: string, percent: number)` | Progresso incrementou (≥5% desde o último) |
| `completed` | `(jobId: string)` | Job concluiu com sucesso; `.xlsx` disponível |
| `failed` | `(jobId: string, message: string)` | Job falhou; pode haver retry automático |
| `cancelled` | `(jobId: string)` | Cancelamento confirmado |

Exemplo de cliente (TypeScript):

```ts
connection.on('progress', (jobId: string, pct: number) => {
  console.log(`[${jobId}] ${pct}%`)
})
await connection.invoke('SubscribeToJob', jobId)
```

## Formato de erros

Todas as respostas de erro seguem o `application/problem+json` do RFC 7807:

```json
{
  "status": 409,
  "title": "Conflito",
  "detail": "Job não pode ser cancelado no estado atual.",
  "type": "ConflictException",
  "instance": "/api/jobs/abc123/cancel"
}
```

| Código | Exceção interna | Significado |
|---|---|---|
| 400 | `ValidationException` | Entrada inválida |
| 401 | `UnauthorizedException` | Não autenticado |
| 403 | `ForbiddenException` | Autenticado, mas sem permissão |
| 404 | `NotFoundException` | Recurso não existe |
| 409 | `ConflictException` | Estado inválido para a operação |
| 500 | qualquer outra | Erro inesperado (detalhe só em Development) |
