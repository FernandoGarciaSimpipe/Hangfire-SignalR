import { Navigate, useLocation } from 'react-router-dom'
import type { ReactNode } from 'react'
import { useAuth } from '../hooks/useAuth'

/** Redireciona para `/login` se o usuário não estiver autenticado. */
export function ProtectedRoute({ children }: { children: ReactNode }) {
  const { auth } = useAuth()
  const location = useLocation()

  if (!auth) {
    return <Navigate to="/login" replace state={{ from: location }} />
  }
  return <>{children}</>
}
