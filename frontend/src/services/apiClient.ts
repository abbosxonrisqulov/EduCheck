import axios, { AxiosError, type InternalAxiosRequestConfig } from 'axios'
import type { AuthResponse } from '../types/api'
import { tokenStore } from './tokenStore'

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL ?? ''

export const api = axios.create({
  baseURL: `${API_BASE_URL}/api/v1`,
  headers: { Accept: 'application/json' },
})

/** Sessiya tugaganda (refresh ham ishlamasa) AuthProvider shu orqali xabar oladi. */
let onSessionExpired: (() => void) | null = null
export const setSessionExpiredHandler = (handler: (() => void) | null) => {
  onSessionExpired = handler
}

api.interceptors.request.use((config) => {
  const token = tokenStore.getAccessToken()
  if (token) config.headers.Authorization = `Bearer ${token}`
  return config
})

// Bir vaqtda bir nechta so'rov 401 olsa, refresh faqat bir marta yuboriladi (token rotation buzilmasligi uchun).
let refreshPromise: Promise<AuthResponse> | null = null

export function refreshSession(): Promise<AuthResponse> {
  const refreshToken = tokenStore.getRefreshToken()
  if (!refreshToken) return Promise.reject(new Error('Refresh token yo‘q'))

  refreshPromise ??= axios
    .post<AuthResponse>(`${API_BASE_URL}/api/v1/auth/refresh`, { refreshToken })
    .then(({ data }) => {
      tokenStore.setAccessToken(data.accessToken)
      tokenStore.setRefreshToken(data.refreshToken)
      return data
    })
    .finally(() => {
      refreshPromise = null
    })
  return refreshPromise
}

type RetryableConfig = InternalAxiosRequestConfig & { _retried?: boolean }

api.interceptors.response.use(
  (response) => response,
  async (error: AxiosError) => {
    const config = error.config as RetryableConfig | undefined
    const isAuthCall = config?.url?.startsWith('/auth/')
    if (error.response?.status !== 401 || !config || config._retried || isAuthCall) {
      throw error
    }

    config._retried = true
    try {
      await refreshSession()
    } catch {
      tokenStore.clear()
      onSessionExpired?.()
      throw error
    }
    return api(config)
  },
)

interface ProblemDetails {
  title?: string
  detail?: string
  errors?: Record<string, string[]>
}

/** Backend ProblemDetails javobidan foydalanuvchiga ko'rsatiladigan xabarni ajratadi. */
export function getErrorMessage(error: unknown): string {
  if (axios.isAxiosError<ProblemDetails>(error)) {
    if (!error.response) return 'Serverga ulanib bo‘lmadi. Backend ishga tushganini tekshiring.'
    const data = error.response.data
    if (data?.errors) {
      return Object.values(data.errors).flat().join(' ')
    }
    if (data?.detail) return data.detail
    if (error.response.status === 403) return 'Bu amal uchun ruxsatingiz yo‘q.'
    if (error.response.status === 429) return 'So‘rovlar juda ko‘p. Bir daqiqadan so‘ng urinib ko‘ring.'
    return data?.title ?? `Xato: ${error.response.status}`
  }
  return error instanceof Error ? error.message : String(error)
}
