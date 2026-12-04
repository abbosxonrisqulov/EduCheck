import { Navigate, Outlet, useLocation } from 'react-router'
import { useAuth } from '../hooks/useAuth'
import type { UserRole } from '../types/api'
import i18n from '../i18n'
import { Spinner } from './ui'

/** Kirmagan foydalanuvchini login sahifasiga, ruxsati yo'q rolni bosh sahifaga yo'naltiradi. */
export function RequireAuth({ roles }: { roles?: UserRole[] }) {
  const { user, initializing } = useAuth()
  const location = useLocation()

  if (initializing) return <Spinner label={i18n.t('common.restoringSession')} />
  if (!user) return <Navigate to="/login" replace state={{ from: location.pathname }} />
  if (roles && !roles.includes(user.role)) return <Navigate to="/" replace />
  return <Outlet />
}
