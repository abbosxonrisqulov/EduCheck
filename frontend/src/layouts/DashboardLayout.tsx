import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { NavLink, Outlet, useNavigate } from 'react-router'
import { LanguageSwitcher } from '../components/LanguageSwitcher'
import { NotificationBell } from '../components/NotificationBell'
import { useAuth } from '../hooks/useAuth'
import type { UserRole } from '../types/api'
import { roleLabels } from '../types/labels'

interface NavItem {
  to: string
  /** nav.* tarjima kaliti */
  label: string
  roles: UserRole[]
}

const navItems: NavItem[] = [
  { to: '/', label: 'home', roles: ['Admin', 'Teacher', 'Student'] },
  { to: '/student/assignments', label: 'myAssignments', roles: ['Student'] },
  { to: '/student/results', label: 'myResults', roles: ['Student'] },
  { to: '/student/achievements', label: 'achievements', roles: ['Student'] },
  { to: '/calendar', label: 'calendar', roles: ['Admin', 'Teacher', 'Student'] },
  { to: '/admin/users', label: 'users', roles: ['Admin'] },
  { to: '/teacher/subjects', label: 'subjects', roles: ['Admin', 'Teacher'] },
  { to: '/teacher/groups', label: 'groups', roles: ['Admin', 'Teacher'] },
  { to: '/teacher/assignments', label: 'assignments', roles: ['Admin', 'Teacher'] },
  { to: '/teacher/statistics', label: 'statistics', roles: ['Admin', 'Teacher'] },
  { to: '/teacher/analytics', label: 'analytics', roles: ['Admin', 'Teacher'] },
  { to: '/teacher/similarity', label: 'similarity', roles: ['Admin', 'Teacher'] },
  { to: '/admin/audit', label: 'audit', roles: ['Admin'] },
  { to: '/notifications', label: 'notifications', roles: ['Admin', 'Teacher', 'Student'] },
]

export function DashboardLayout() {
  const { t } = useTranslation()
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
                {t(`nav.${item.label}`)}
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
            aria-label={t('nav.menu')}
          >
            ☰
          </button>
          <div className="topbar__user">
            <LanguageSwitcher />
            <NotificationBell />
            <span>
              <strong>
                {user.firstName} {user.lastName}
              </strong>
              <span className="muted"> · {roleLabels[user.role]}</span>
            </span>
            <button type="button" className="btn btn--ghost" onClick={handleLogout}>
              {t('nav.logout')}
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
