# Troubleshooting

## Backend

### `JWT Key precisa ter pelo menos 32 caracteres`
Configure `Jwt:Key` em `appsettings.json` (dev) ou `JWT_KEY` no `docker-compose.yml` com uma string de 32+ chars.

### Porta 5080 já em uso
- Backend manual: edite `Properties/launchSettings.json` e troque `applicationUrl`.
- Docker: edite a porta mapeada em `docker-compose.yml` (`"5080:8080"` → `"5090:8080"`) e atualize `VITE_API_URL`.

### `database is locked` (SQLite)
SQLite é single-writer. Garanta que há **um processo** rodando a API de cada vez. Se fechou mal, pode haver `.db-wal` travado — delete `app.db-wal` e `app.db-shm` e suba novamente.

### Jobs não executam
- Abra `/hangfire` e veja se há um **Server** registrado na aba "Servers". Se não, a API não subiu corretamente.
- Confira os logs: `info: Hangfire.BackgroundJobServer[0] Starting Hangfire Server...`

### Hangfire Dashboard 403 em produção
O filtro exige role `admin`. Loge como admin (`admin@local / Admin#123` é o seed) ou ajuste `AdminDashboardAuthFilter`.

### `.xlsx` corrompido ao baixar
Geralmente é cache do navegador. Faça hard-refresh (Ctrl+Shift+R) ou limpe cache. Em último caso, teste via Swagger.

## Frontend

### SignalR não conecta
- Verifique no DevTools → Network que o WebSocket em `/hubs/jobs` retorna 101 (Switching Protocols).
- Se retorna 401: seu JWT expirou — relogue.
- Confira CORS: o backend precisa incluir `http://localhost:5173` em `Cors:Origins`.

### 401 em todas as requests
- Token expirou. O app deveria redirecionar para `/login`; se não, limpe o `localStorage` (`hangfire-study.token` e `hangfire-study.auth`) e recarregue.

### "Nenhum job ainda" mas você já criou
- Filtramos por `UserId`. Se mudou de usuário, os jobs de outro não aparecem. Confira o header do dashboard.

### Progresso trava em 0%
- SignalR desconectou. Veja o badge no topo do dashboard — se está "Desconectado", o backend pode ter caído.

## Docker

### Build falha no `npm ci`
Rode localmente primeiro (`cd frontend/web && npm install`) para ver o erro real. Pode ser versão de Node incompatível — o Dockerfile usa `node:22-alpine`.

### Volume `api-data` com dados antigos
`docker compose down -v` remove o volume. Depois `up --build` recria tudo limpo.

### "connection refused" entre containers
Se customizou a `VITE_API_URL` para usar o nome do service (`http://api:8080`), lembre: o **browser** roda fora do Docker network. Use `http://localhost:5080` como default.
