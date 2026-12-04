import { useState } from 'react'
import { NavLink, Outlet, useNavigate } from 'react-router'
import { useAuth } from '../hooks/useAuth'
import type { UserRole } from '../types/api'
import { roleLabels } from '../types/labels'

interface NavItem {
  to: string
  label: string
  roles: UserRole[]
}

const navItems: NavItem[] = [
  { to: '/', label: 'Bosh sahifa', roles: ['Admin', 'Teacher', 'Student'] },
  { to: '/student/assignments', label: 'Topshiriqlarim', roles: ['Student'] },
  { to: '/admin/users', label: 'Foydalanuvchilar', roles: ['Admin'] },
  { to: '/teacher/subjects', label: 'Fanlar', roles: ['Admin', 'Teacher'] },
  { to: '/teacher/groups', label: 'Guruhlar', roles: ['Admin', 'Teacher'] },
  { to: '/teacher/assignments', label: 'Topshiriqlar', roles: ['Admin', 'Teacher'] },
]

export function DashboardLayout() {
  const { user, logout } = useAuth()
  const navigate = useNavigate()
  const [menuOpen, setMenuOpen] = useState(false)
  if (!user) return null

  const handleLogout = async () => {
    await logout()
    navigate('/login', { replace: true })
  }

  return (
    <div className={`shell${menuOpen ? ' shell--menu-open' : ''}`}>
      <aside className="sidebar">
        <div className="sidebar__brand">
          <span className="logo">EduCheck</span>
        </div>
        <nav className="sidebar__nav" onClick={() => setMenuOpen(false)}>
          {navItems
            .filter((item) => item.roles.includes(user.role))
            .map((item) => (
              <NavLink key={item.to} to={item.to} end={item.to === '/'} className="sidebar__link">
                {item.label}
              </NavLink>
            ))}
        </nav>
      </aside>
      <div className="shell__main">
        <header className="topbar">
          <button
            type="button"
            className="btn btn--ghost btn--icon topbar__menu"
            onClick={() => setMenuOpen((o) => !o)}
            aria-label="Menyu"
          >
            ☰
          </button>
          <div className="topbar__user">
            <span>
              <strong>
                {user.firstName} {user.lastName}
              </strong>
              <span className="muted"> · {roleLabels[user.role]}</span>
            </span>
            <button type="button" className="btn btn--ghost" onClick={handleLogout}>
              Chiqish
            </button>
          </div>
        </header>
        <main className="content">
          <Outlet />
        </main>
      </div>
      {menuOpen && <div className="shell__backdrop" onClick={() => setMenuOpen(false)} />}
    </div>
  )
}
