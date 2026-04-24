/** Resposta retornada por `/api/auth/login` e `/api/auth/register`. */
export interface AuthResponse {
  token: string
  expiresAt: string
  email: string
  role: 'user' | 'admin'
}

/** Estrutura decodificada do contexto de autenticação no cliente. */
export interface AuthState {
  token: string
  email: string
  role: 'user' | 'admin'
  expiresAt: string
}
