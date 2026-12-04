import type { AuthResponse, User } from '../types/api'
import { api } from './apiClient'

export interface RegisterInput {
  email: string
  password: string
  firstName: string
  lastName: string
}

export const authService = {
  login: (email: string, password: string) =>
    api.post<AuthResponse>('/auth/login', { email, password }).then((r) => r.data),
  register: (input: RegisterInput) => api.post<User>('/auth/register', input).then((r) => r.data),
  logout: (refreshToken: string) => api.post('/auth/logout', { refreshToken }),
  me: () => api.get<User>('/auth/me').then((r) => r.data),
  updateLanguage: (language: string) => api.put<User>('/auth/me/language', { language }).then((r) => r.data),
}
