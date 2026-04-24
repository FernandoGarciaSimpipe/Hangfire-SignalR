import { HubConnection, HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr'
import { API_BASE_URL, getStoredToken } from '../api/httpClient'

/**
 * Constrói uma conexão SignalR apontando para o `JobsHub` do backend.
 *
 * Convenção de eventos recebidos (servidor → cliente):
 * - `started(jobId)`
 * - `progress(jobId, percent)`
 * - `completed(jobId)`
 * - `failed(jobId, message)`
 * - `cancelled(jobId)`
 *
 * Métodos invocáveis no hub (cliente → servidor):
 * - `SubscribeToJob(jobId)`
 * - `UnsubscribeFromJob(jobId)`
 */
export function buildConnection(): HubConnection {
  return new HubConnectionBuilder()
    .withUrl(`${API_BASE_URL}/hubs/jobs`, {
      accessTokenFactory: () => getStoredToken() ?? '',
    })
    .withAutomaticReconnect([0, 2000, 5000, 10_000, 15_000])
    .configureLogging(LogLevel.Warning)
    .build()
}

export async function ensureStarted(conn: HubConnection) {
  if (conn.state === HubConnectionState.Disconnected) {
    await conn.start()
  }
}
