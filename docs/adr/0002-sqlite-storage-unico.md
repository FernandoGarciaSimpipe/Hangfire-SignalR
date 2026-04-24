# ADR 0002 — SQLite como storage único (dev/estudo)

- **Status**: Aceito (para o escopo de estudo)
- **Data**: 2026-04-20

## Contexto

O projeto precisa de:
- Um banco para dados de negócio (usuários, metadados de jobs).
- Um storage para o Hangfire (jobs, estado, filas).

Alternativas: SQL Server, PostgreSQL (ambos exigem container extra), SQLite (arquivo local), Redis (perde durabilidade sem config adicional).

## Decisão

Usar **SQLite** para ambos, em **dois arquivos separados**:
- `app.db` — DbContext de negócio (EF Core + `Microsoft.EntityFrameworkCore.Sqlite`).
- `hangfire.db` — Hangfire Storage (via `Hangfire.Storage.SQLite`).

## Justificativa

- **Zero setup**: sem containers auxiliares, sem credenciais. Um `dotnet run` basta.
- **Perfeito para estudo**: o objetivo é entender Hangfire + SignalR, não gerenciar um broker.
- **Dois arquivos, não um**:
  - O schema do Hangfire é mantido pela própria biblioteca; não queremos que migrations de negócio misturem com as deles.
  - Facilita dropar uma coisa sem tocar na outra (ex.: limpar filas sem perder usuários).
- **Prod-like o suficiente**: o padrão de "DbContext + storage da fila" espelha o que aconteceria com PostgreSQL, só mudando o connection string.

## Consequências

**Positivas**:
- Experiência de dev excelente (rápido, zero dependência externa).
- Tudo versionável e exportável: basta copiar os `.db`.

**Negativas**:
- **Single-writer**: SQLite não escala horizontalmente. Para múltiplas instâncias da API é inviável.
- Backups mais rudimentares (copiar arquivo com a API parada ou usar `VACUUM INTO`).
- Algumas features de Hangfire podem ter performance diferente em SQLite (o provider é mantido pela comunidade).

## Como migrar para PostgreSQL amanhã

1. Trocar `Microsoft.EntityFrameworkCore.Sqlite` → `Npgsql.EntityFrameworkCore.PostgreSQL`.
2. Trocar `Hangfire.Storage.SQLite` → `Hangfire.PostgreSql`.
3. Atualizar connection strings em `appsettings`/compose.
4. Adicionar um service `db` no `docker-compose.yml`.

Nenhum código de feature precisa mudar.
