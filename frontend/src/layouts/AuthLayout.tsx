import { Navigate, Outlet } from 'react-router'
import { Spinner } from '../components/ui'
import { useAuth } from '../hooks/useAuth'

export function AuthLayout() {
  const { user, initializing } = useAuth()
  if (initializing) return <Spinner label="Sessiya tiklanmoqda…" />
  if (user) return <Navigate to="/" replace />

  return (
    <div className="auth-layout">
      <div className="auth-layout__brand">
        <span className="logo">EduCheck</span>
        <p>Informatika uy vazifalarini avtomatik tekshirish platformasi</p>
      </div>
      <main className="auth-layout__card">
        <Outlet />
      </main>
    </div>
  )
}
