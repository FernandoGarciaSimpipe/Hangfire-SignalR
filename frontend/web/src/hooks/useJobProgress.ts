import { useContext, useEffect } from 'react'
import { HubConnectionState } from '@microsoft/signalr'
import { SignalRContext } from '../context/SignalRContext'

/** Payload dos callbacks do hook. Todos recebem o `jobId` como primeiro argumento. */
export interface JobProgressHandlers {
  onStarted?: (jobId: string) => void
  onProgress?: (jobId: string, percent: number) => void
  onCompleted?: (jobId: string) => void
  onFailed?: (jobId: string, message: string) => void
  onCancelled?: (jobId: string) => void
}

/**
 * Inscreve a conexão SignalR corrente no grupo do `jobId` informado
 * e registra handlers para os eventos do hub.
 *
 * - Chama `SubscribeToJob` ao conectar e `UnsubscribeFromJob` ao desmontar.
 * - Filtra callbacks por `jobId` para que o mesmo hook possa ser usado
 *   em várias instâncias simultaneamente.
 */
export function useJobProgress(jobId: string | null | undefined, handlers: JobProgressHandlers) {
  const { connection, state } = useContext(SignalRContext)

  useEffect(() => {
    if (!connection || !jobId || state !== HubConnectionState.Connected) return

    const onStarted = (id: string) => {
      if (id === jobId) handlers.onStarted?.(id)
    }
    const onProgress = (id: string, pct: number) => {
      if (id === jobId) handlers.onProgress?.(id, pct)
    }
    const onCompleted = (id: string) => {
      if (id === jobId) handlers.onCompleted?.(id)
    }
    const onFailed = (id: string, message: string) => {
      if (id === jobId) handlers.onFailed?.(id, message)
    }
    const onCancelled = (id: string) => {
      if (id === jobId) handlers.onCancelled?.(id)
    }

    connection.on('started', onStarted)
    connection.on('progress', onProgress)
    connection.on('completed', onCompleted)
    connection.on('failed', onFailed)
    connection.on('cancelled', onCancelled)

    connection.invoke('SubscribeToJob', jobId).catch((err) => {
      console.warn('[SignalR] SubscribeToJob falhou', err)
    })

    return () => {
      connection.off('started', onStarted)
      connection.off('progress', onProgress)
      connection.off('completed', onCompleted)
      connection.off('failed', onFailed)
      connection.off('cancelled', onCancelled)
      connection.invoke('UnsubscribeFromJob', jobId).catch(() => void 0)
    }
    // Não queremos refazer se o objeto `handlers` mudar de referência a cada render.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [connection, state, jobId])
}
