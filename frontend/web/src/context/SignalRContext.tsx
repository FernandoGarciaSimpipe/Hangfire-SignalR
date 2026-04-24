import { HubConnection, HubConnectionState } from '@microsoft/signalr'
import { createContext, useEffect, useMemo, useState, type ReactNode } from 'react'
import { buildConnection, ensureStarted } from '../signalr/connection'
import { useAuth } from '../hooks/useAuth'

interface SignalRContextValue {
  connection: HubConnection | null
  state: HubConnectionState
}

// eslint-disable-next-line react-refresh/only-export-components
export const SignalRContext = createContext<SignalRContextValue>({
  connection: null,
  state: HubConnectionState.Disconnected,
})

/**
 * Mantém uma única conexão SignalR compartilhada por toda a árvore.
 * Inicia ao logar, para ao deslogar. Reconexão automática é tratada pelo builder.
 */
export function SignalRProvider({ children }: { children: ReactNode }) {
  const { auth } = useAuth()
  const [connection, setConnection] = useState<HubConnection | null>(null)
  const [state, setState] = useState<HubConnectionState>(HubConnectionState.Disconnected)

  useEffect(() => {
    if (!auth) {
      setConnection(null)
      setState(HubConnectionState.Disconnected)
      return
    }

    const conn = buildConnection()
    setConnection(conn)

    conn.onreconnecting(() => setState(HubConnectionState.Reconnecting))
    conn.onreconnected(() => setState(HubConnectionState.Connected))
    conn.onclose(() => setState(HubConnectionState.Disconnected))

    ensureStarted(conn)
      .then(() => setState(HubConnectionState.Connected))
      .catch((err) => console.error('[SignalR] falha ao conectar', err))

    return () => {
      conn.stop().catch(() => void 0)
    }
  }, [auth])

  const value = useMemo(() => ({ connection, state }), [connection, state])
  return <SignalRContext.Provider value={value}>{children}</SignalRContext.Provider>
}
