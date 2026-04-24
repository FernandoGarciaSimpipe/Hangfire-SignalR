import { httpClient } from './httpClient'
import type { AuthResponse } from '../types/auth'

export const authApi = {
  login(email: string, password: string) {
    return httpClient
      .post<AuthResponse>('/api/auth/login', { email, password })
      .then((r) => r.data)
  },
  register(email: string, password: string) {
    return httpClient
      .post<AuthResponse>('/api/auth/register', { email, password })
      .then((r) => r.data)
  },
}
