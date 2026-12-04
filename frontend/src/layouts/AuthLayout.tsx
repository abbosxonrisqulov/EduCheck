import { useTranslation } from 'react-i18next'
import { Navigate, Outlet } from 'react-router'
import { LanguageSwitcher } from '../components/LanguageSwitcher'
import { Spinner } from '../components/ui'
import { useAuth } from '../hooks/useAuth'

export function AuthLayout() {
  const { t } = useTranslation()
  const { user, initializing } = useAuth()
  if (initializing) return <Spinner label={t('common.restoringSession')} />
  if (user) return <Navigate to="/" replace />

  return (
    <div className="auth-layout">
      <div className="auth-layout__brand">
        <span className="logo">EduCheck</span>
        <p>{t('auth.tagline')}</p>
        <LanguageSwitcher />
      </div>
      <main className="auth-layout__card">
        <Outlet />
      </main>
    </div>
  )
}
