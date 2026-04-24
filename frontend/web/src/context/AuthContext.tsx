import { createContext, useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { authApi } from '../api/authApi'
import { getStoredToken, storeToken } from '../api/httpClient'
import type { AuthState } from '../types/auth'

interface AuthContextValue {
  auth: AuthState | null
  login: (email: string, password: string) => Promise<void>
  register: (email: string, password: string) => Promise<void>
  logout: () => void
}

/** Contexto consumido via `useAuth()` em `hooks/useAuth.ts`. */
// eslint-disable-next-line react-refresh/only-export-components
export const AuthContext = createContext<AuthContextValue | null>(null)

const STATE_KEY = 'hangfire-study.auth'

function readState(): AuthState | null {
  const raw = localStorage.getItem(STATE_KEY)
  if (!raw) return null
  try {
    const parsed = JSON.parse(raw) as AuthState
    if (new Date(parsed.expiresAt).getTime() < Date.now()) return null
    return parsed
  } catch {
    return null
  }
}

/**
 * Provedor de autenticação. Persiste o token + metadados em `localStorage`
 * e reage ao evento global `auth:logout` disparado pelo interceptor do axios
 * em respostas 401.
 */
export function AuthProvider({ children }: { children: ReactNode }) {
  const [auth, setAuth] = useState<AuthState | null>(() => {
    const s = readState()
    if (s) storeToken(s.token)
    else storeToken(getStoredToken())
    return s
  })

  const login = useCallback(async (email: string, password: string) => {
    const r = await authApi.login(email, password)
    const state: AuthState = { token: r.token, email: r.email, role: r.role, expiresAt: r.expiresAt }
    localStorage.setItem(STATE_KEY, JSON.stringify(state))
    storeToken(r.token)
    setAuth(state)
  }, [])

  const register = useCallback(async (email: string, password: string) => {
    const r = await authApi.register(email, password)
    const state: AuthState = { token: r.token, email: r.email, role: r.role, expiresAt: r.expiresAt }
    localStorage.setItem(STATE_KEY, JSON.stringify(state))
    storeToken(r.token)
    setAuth(state)
  }, [])

  const logout = useCallback(() => {
    localStorage.removeItem(STATE_KEY)
    storeToken(null)
    setAuth(null)
  }, [])

  useEffect(() => {
    const handler = () => logout()
    window.addEventListener('auth:logout', handler)
    return () => window.removeEventListener('auth:logout', handler)
  }, [logout])

  const value = useMemo<AuthContextValue>(
    () => ({ auth, login, register, logout }),
    [auth, login, register, logout],
  )
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
