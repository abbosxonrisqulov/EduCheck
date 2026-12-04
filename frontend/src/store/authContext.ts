import { createContext } from 'react'
import type { LanguageCode } from '../i18n'
import type { User } from '../types/api'

export interface AuthState {
  user: User | null
  /** Sahifa ochilganda sessiya tiklanayotgan payt. */
  initializing: boolean
  login: (email: string, password: string) => Promise<User>
  logout: () => Promise<void>
  /** Interfeys tilini o'zgartiradi (kirgan bo'lsa, profilga ham saqlanadi). */
  setLanguage: (code: LanguageCode) => Promise<void>
}

export const AuthContext = createContext<AuthState | null>(null)
