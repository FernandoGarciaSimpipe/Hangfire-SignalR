# Hangfire + SignalR Study

Projeto de estudo que demonstra como substituir **RabbitMQ** por **Hangfire (filas com prioridade) + SignalR (progresso em tempo real)** numa aplicação ASP.NET Core + React.

> Cenário simulado: o usuário enfileira um "processamento pesado" que gera uma planilha `.xlsx`. O backend executa em background respeitando prioridades, envia progresso ao vivo para o navegador e disponibiliza o arquivo para download quando conclui.

## Sumário

- [Arquitetura](#arquitetura)
- [Stack](#stack)
- [Pré-requisitos](#pré-requisitos)
- [Rodar com Docker (2 minutos)](#rodar-com-docker-2-minutos)
- [Rodar manualmente (dev)](#rodar-manualmente-dev)
- [Variáveis de ambiente](#variáveis-de-ambiente)
- [Credenciais seed](#credenciais-seed)
- [Links para documentação detalhada](#documentação)

## Arquitetura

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

**Prioridade em 1 linha**: o worker escuta as filas na ordem `critical → default → low`. Não há lógica customizada — Hangfire sempre drena filas superiores antes das inferiores.

Detalhes em [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md).

## Stack

- **Backend**: .NET 10, ASP.NET Core, Hangfire 1.8, EF Core SQLite, SignalR, ClosedXML, JWT (HS256), BCrypt, Swagger
- **Frontend**: React 19 + TypeScript, Vite, TanStack Query, Axios, `@microsoft/signalr`, React Router, Tailwind CSS, Zod
- **Storage**: SQLite (um arquivo para dados de negócio, outro para Hangfire) + disco local para `.xlsx`
- **Organização**: single-project no backend (pastas por feature) + SPA separada

## Pré-requisitos

Para rodar **com Docker**:
- Docker Desktop 4.x+ (ou Docker Engine + Compose v2)

Para rodar **manualmente**:
- [.NET SDK 10](https://dotnet.microsoft.com/download) (runtime 8 também funciona, mas o template precisa do SDK 10)
- [Node.js 20+](https://nodejs.org) e npm 10+

## Rodar com Docker (2 minutos)

```bash
docker compose up --build
```

- API: <http://localhost:5080>
- Swagger: <http://localhost:5080/swagger>
- Hangfire Dashboard: <http://localhost:5080/hangfire>
- Frontend: <http://localhost:5173>

Para parar: `docker compose down`. Os dados (SQLite + arquivos gerados) ficam no volume `api-data`; para limpar tudo: `docker compose down -v`.

## Rodar manualmente (dev)

### 1. Backend

```bash
cd backend/HangfireStudy.Api
dotnet run
```

Sobe em <http://localhost:5080> e abre o Swagger automaticamente. Na primeira execução cria `app.db`, `hangfire.db` e o usuário seed.

### 2. Frontend

Em outro terminal:

```bash
cd frontend/web
npm install
npm run dev
```

Sobe em <http://localhost:5173>.

## Variáveis de ambiente

### Backend (`backend/HangfireStudy.Api/appsettings.json`)

| Chave | Default | Descrição |
|---|---|---|
| `Jwt:Issuer` | `HangfireStudy` | Emissor do JWT |
| `Jwt:Audience` | `HangfireStudy.Clients` | Audiência |
| `Jwt:Key` | (dev) | **Trocar em prod.** Chave simétrica, 32+ chars |
| `Jwt:ExpirationMinutes` | `480` | Validade do token |
| `Database:AppDbPath` | `app.db` | Caminho do SQLite de negócio |
| `Database:HangfireDbPath` | `hangfire.db` | SQLite do Hangfire |
| `Storage:LocalPath` | `storage` | Pasta onde os `.xlsx` são salvos |
| `Cors:Origins` | `["http://localhost:5173"]` | Origens permitidas |

No Docker Compose, os nomes são `Database__AppDbPath` etc. (`:` vira `__`).

### Frontend (`frontend/web/.env`)

| Chave | Default | Descrição |
|---|---|---|
| `VITE_API_URL` | `http://localhost:5080` | URL base da API |

Copie `.env.example` para `.env` se quiser sobrescrever.

## Credenciais seed

Criadas automaticamente no primeiro startup:

```
E-mail:  admin@local
Senha:   Admin#123
Role:    admin
```

O role `admin` libera o Hangfire Dashboard em produção.

## Documentação

| Arquivo | O que tem |
|---|---|
| [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) | Fluxo completo, comparativo RabbitMQ × Hangfire+SignalR, estratégias de cancel/retry |
| [`docs/API.md`](docs/API.md) | Contratos REST e SignalR |
| [`docs/STUDY_GUIDE.md`](docs/STUDY_GUIDE.md) | Roteiro pedagógico com 4 experimentos e exercícios |
| [`docs/TROUBLESHOOTING.md`](docs/TROUBLESHOOTING.md) | Problemas comuns e soluções |
| [`docs/adr/`](docs/adr/) | Registros de decisões arquiteturais |
| [`backend/README.md`](backend/README.md) | Detalhes do backend (estrutura, migrations, como adicionar jobs) |
| [`frontend/README.md`](frontend/README.md) | Detalhes do frontend (padrões, scripts, como adicionar páginas) |

O Swagger também traz a documentação viva dos endpoints: <http://localhost:5080/swagger>.

## Fora de escopo

Itens deixados como próximos passos (ver `STUDY_GUIDE.md`):
- Refresh tokens
- Rate limiting
- Observabilidade (OpenTelemetry)
- Testes automatizados
- CI/CD e deploy em cloud
