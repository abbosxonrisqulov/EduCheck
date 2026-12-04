import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { applyLanguage, isLanguage, type LanguageCode } from '../i18n'
import { refreshSession, setSessionExpiredHandler } from '../services/apiClient'
import { authService } from '../services/authService'
import { tokenStore } from '../services/tokenStore'
import type { User } from '../types/api'
import { AuthContext, type AuthState } from './authContext'

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<User | null>(null)
  const [initializing, setInitializing] = useState(() => tokenStore.getRefreshToken() !== null)

  // Sahifa yangilanganda refresh token orqali sessiyani tiklash.
  useEffect(() => {
    if (!tokenStore.getRefreshToken()) return
    let cancelled = false
    refreshSession()
      .then((auth) => !cancelled && setUser(auth.user))
      .catch(() => tokenStore.clear())
      .finally(() => !cancelled && setInitializing(false))
    return () => {
      cancelled = true
    }
  }, [])

  // Kirgandan keyin profildagi til qo'llanadi (boshqa qurilmada tanlangan til ham saqlanadi).
  useEffect(() => {
    if (user && isLanguage(user.preferredLanguage)) applyLanguage(user.preferredLanguage)
  }, [user])

  useEffect(() => {
    setSessionExpiredHandler(() => setUser(null))
    return () => setSessionExpiredHandler(null)
  }, [])

  const login = useCallback(async (email: string, password: string) => {
    const auth = await authService.login(email, password)
    tokenStore.setAccessToken(auth.accessToken)
    tokenStore.setRefreshToken(auth.refreshToken)
    setUser(auth.user)
    return auth.user
  }, [])

  const logout = useCallback(async () => {
    const refreshToken = tokenStore.getRefreshToken()
    try {
      if (refreshToken) await authService.logout(refreshToken)
    } catch {
      // Server javob bermasa ham lokal sessiya tozalanadi.
    } finally {
      tokenStore.clear()
      setUser(null)
    }
  }, [])

  const setLanguage = useCallback(
    async (code: LanguageCode) => {
      applyLanguage(code)
      if (user && user.preferredLanguage !== code) {
        try {
          setUser(await authService.updateLanguage(code))
        } catch {
          // Profilga saqlab bo'lmasa ham interfeys tili o'zgaradi (brauzerda saqlanadi).
        }
      }
    },
    [user],
  )

  const value = useMemo<AuthState>(
    () => ({ user, initializing, login, logout, setLanguage }),
    [user, initializing, login, logout, setLanguage],
  )
  return <AuthContext value={value}>{children}</AuthContext>
}
