import axios, { AxiosError, type AxiosInstance } from 'axios'

/** URL base da API. Trocável por variável Vite (`VITE_API_URL`). */
export const API_BASE_URL = import.meta.env.VITE_API_URL ?? 'http://localhost:5080'

const TOKEN_STORAGE_KEY = 'hangfire-study.token'

export function getStoredToken(): string | null {
  return localStorage.getItem(TOKEN_STORAGE_KEY)
}

export function storeToken(token: string | null) {
  if (token) localStorage.setItem(TOKEN_STORAGE_KEY, token)
  else localStorage.removeItem(TOKEN_STORAGE_KEY)
}

/**
 * Instância axios com interceptors de auth:
 * - request: injeta `Authorization: Bearer <token>` se houver token salvo.
 * - response: em `401`, dispara evento global para deslogar a UI.
 */
export const httpClient: AxiosInstance = axios.create({
  baseURL: API_BASE_URL,
  timeout: 15_000,
})

httpClient.interceptors.request.use((config) => {
  const token = getStoredToken()
  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  }
  return config
})

httpClient.interceptors.response.use(
  (res) => res,
  (err: AxiosError) => {
    if (err.response?.status === 401) {
      storeToken(null)
      window.dispatchEvent(new CustomEvent('auth:logout'))
    }
    return Promise.reject(err)
  },
)

/** Extrai uma mensagem legível de erros da API (ProblemDetails). */
export function extractApiError(err: unknown, fallback = 'Erro inesperado'): string {
  if (axios.isAxiosError(err)) {
    const data = err.response?.data as { detail?: string; title?: string } | undefined
    return data?.detail ?? data?.title ?? err.message ?? fallback
  }
  return fallback
}
