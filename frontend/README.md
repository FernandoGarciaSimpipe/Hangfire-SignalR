# Frontend — Hangfire Study SPA

SPA em React + TypeScript que consome a API e reage em tempo real aos eventos do SignalR.

## Sumário

- [Estrutura de pastas](#estrutura-de-pastas)
- [Padrões usados](#padrões-usados)
- [Fluxo de autenticação](#fluxo-de-autenticação)
- [Fluxo do SignalR](#fluxo-do-signalr)
- [Como adicionar uma página](#como-adicionar-uma-página)
- [Scripts npm](#scripts-npm)
- [Variáveis de ambiente](#variáveis-de-ambiente)

## Estrutura de pastas

```
web/
├── src/
│   ├── main.tsx                 # bootstrap React
│   ├── App.tsx                  # provedores (Query, Router, Auth, SignalR) + rotas
│   ├── index.css                # Tailwind
│   ├── api/
│   │   ├── httpClient.ts        # axios + interceptors JWT
│   │   ├── authApi.ts
│   │   └── jobsApi.ts
│   ├── signalr/
│   │   └── connection.ts        # builder do HubConnection
│   ├── context/
│   │   ├── AuthContext.tsx      # token em localStorage + logout event
│   │   └── SignalRContext.tsx   # uma conexão compartilhada
│   ├── hooks/
│   │   ├── useAuth.ts
│   │   ├── useJobs.ts           # TanStack Query: list/enqueue/cancel/retry
│   │   └── useJobProgress.ts    # inscreve a conexão num jobId
│   ├── pages/
│   │   ├── LoginPage.tsx
│   │   ├── RegisterPage.tsx
│   │   └── DashboardPage.tsx
│   ├── components/
│   │   ├── ProtectedRoute.tsx
│   │   ├── UploadForm.tsx
│   │   ├── JobList.tsx
│   │   ├── JobRow.tsx
│   │   ├── PriorityBadge.tsx / StatusBadge.tsx / ProgressBar.tsx
│   └── types/
│       ├── auth.ts
│       └── job.ts
└── nginx.conf                   # usado no container de produção
```

## Padrões usados

- **Separação clara entre REST (TanStack Query) e push (SignalR)**: Query cuida do cache e polling leve (fallback de 5s), SignalR invalida o cache ao receber eventos. Assim a UI não "pisca" se a conexão cair.
- **Uma única conexão SignalR** compartilhada via `SignalRContext`. Cada linha de job se inscreve no grupo do seu ID — o hook `useJobProgress` faz subscribe/unsubscribe com cleanup.
- **Token em `localStorage` + evento global**: no 401, o interceptor dispara `auth:logout` e o `AuthProvider` limpa o estado. Evita prop drilling e mantém o axios desacoplado do React.
- **Validação com Zod** em inputs sensíveis (formulário de enqueue). Mensagens de erro do backend são extraídas via `extractApiError` (lê `ProblemDetails`).
- **Tailwind CSS** com tema escuro fixo. Componentes pequenos e composíveis (`PriorityBadge`, `StatusBadge`, `ProgressBar`) em vez de uma lib de UI pesada.

## Fluxo de autenticação

```mermaid
sequenceDiagram
    participant UI
    participant Auth as AuthProvider
    participant API
    participant LS as localStorage

    UI->>Auth: login(email, pwd)
    Auth->>API: POST /api/auth/login
    API-->>Auth: { token, expiresAt, ... }
    Auth->>LS: set hangfire-study.auth
    UI->>Auth: (via hook) auth = {...}
    Note over UI,API: Requests subsequentes levam Authorization: Bearer <token>
    API-->>UI: 401 (token expirou)
    UI->>Auth: evento auth:logout
    Auth->>LS: remove chave
    UI->>UI: Navigate to /login
```

## Fluxo do SignalR

```mermaid
sequenceDiagram
    participant UI as JobRow
    participant Hook as useJobProgress
    participant Ctx as SignalRContext
    participant Hub as Backend JobsHub

    UI->>Hook: useJobProgress(jobId, handlers)
    Hook->>Ctx: obter connection
    Hook->>Hub: SubscribeToJob(jobId)
    Hub-->>Hook: eventos progress/completed/...
    Hook->>UI: callback filtrado por jobId
    UI->>Hook: unmount
    Hook->>Hub: UnsubscribeFromJob(jobId)
```

O hook filtra pelo `jobId` recebido, então vários `<JobRow>` simultâneos funcionam sem conflito.

## Como adicionar uma página

1. Crie `src/pages/MinhaPage.tsx`.
2. Registre a rota em `src/App.tsx` dentro de `<Routes>`:
   ```tsx
   <Route
     path="/minha"
     element={
       <ProtectedRoute>
         <MinhaPage />
       </ProtectedRoute>
     }
   />
   ```
3. Use hooks existentes (`useAuth`, `useJobsQuery`, etc.) ou crie novos em `src/hooks/`.

## Scripts npm

| Comando | O que faz |
|---|---|
| `npm run dev` | Dev server com HMR em <http://localhost:5173> |
| `npm run build` | `tsc -b && vite build` — type-check estrito + build de produção |
| `npm run preview` | Serve o build localmente |
| `npm run lint` | ESLint |

## Variáveis de ambiente

Todas prefixadas com `VITE_` (exigência do Vite).

| Chave | Default | Descrição |
|---|---|---|
| `VITE_API_URL` | `http://localhost:5080` | URL base do backend (REST + SignalR) |

Copie `.env.example` para `.env` e ajuste.
