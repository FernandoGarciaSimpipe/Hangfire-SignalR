import { useContext } from 'react'
import { AuthContext } from '../context/AuthContext'

/** Hook tipado para consumir o `AuthContext`. Lança se usado fora do provider. */
export function useAuth() {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth precisa estar dentro de <AuthProvider>.')
  return ctx
}
