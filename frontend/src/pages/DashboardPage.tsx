import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import i18n from '../i18n'
import { Alert, PageHeader, Spinner } from '../components/ui'
import { useAsync } from '../hooks/useAsync'
import { useAuth } from '../hooks/useAuth'
import { getHealth } from '../services/healthService'
import { assignmentsService, groupsService, subjectsService } from '../services/teachingService'
import { usersService } from '../services/usersService'
import { studentService } from '../services/studentService'
import type { User } from '../types/api'
import { formatDateTime } from '../utils/format'
import { isActive } from '../utils/studentAssignments'

interface Stat {
  label: string
  value: number
  to: string
}

async function loadStats(user: User): Promise<Stat[]> {
  if (user.role === 'Student') return []
  const [subjects, groups, assignments] = await Promise.all([
    subjectsService.list(),
    groupsService.list(),
    assignmentsService.list(),
  ])
  const stats: Stat[] = [
    { label: i18n.t(user.role === 'Admin' ? 'dashboard.subjects' : 'dashboard.mySubjects'), value: subjects.length, to: '/teacher/subjects' },
    { label: i18n.t('dashboard.groups'), value: groups.length, to: '/teacher/groups' },
    { label: i18n.t('dashboard.assignments'), value: assignments.length, to: '/teacher/assignments' },
    {
      label: i18n.t('dashboard.published'),
      value: assignments.filter((a) => a.status === 'Published').length,
      to: '/teacher/assignments?status=Published',
    },
  ]
  if (user.role === 'Admin') {
    const users = await usersService.list({ pageSize: 1 })
    stats.unshift({ label: i18n.t('dashboard.users'), value: users.total, to: '/admin/users' })
  }
  return stats
}

export function DashboardPage() {
  const { t, i18n: { language } } = useTranslation()
  const { user } = useAuth()
  const stats = useAsync(() => loadStats(user!), [user, language])
  const health = useAsync(() => getHealth(), [])

  return (
    <>
      <PageHeader title={t('dashboard.welcome', { name: user!.firstName })} subtitle={t('dashboard.subtitle')} />

      {user!.role === 'Student' ? (
        <StudentHome />
      ) : (
        <>
          <Alert>{stats.error}</Alert>
          {stats.loading ? (
            <Spinner />
          ) : (
            <div className="stats">
              {stats.data?.map((s) => (
                <Link key={s.label} to={s.to} className="stat">
                  <span className="stat__value">{s.value}</span>
                  <span className="stat__label">{s.label}</span>
                </Link>
              ))}
            </div>
          )}
        </>
      )}

      <section className="card card--muted">
        <h2>{t('dashboard.backendStatus')}</h2>
        {health.loading && <p>{t('dashboard.checking')}</p>}
        {health.data && (
          <p className="ok">
            ✅ {health.data.status} · {health.data.service} v{health.data.version} ({health.data.environment})
          </p>
        )}
        {health.error && <p className="error">❌ {health.error}</p>}
      </section>
    </>
  )
}

function StudentHome() {
  const { t } = useTranslation()
  const assignments = useAsync(() => studentService.listAssignments(), [])
  const active = assignments.data?.filter((a) => isActive(a)) ?? []
  return (
    <section className="card">
      <h2>{t('dashboard.upcoming')}</h2>
      <Alert>{assignments.error}</Alert>
      {assignments.loading ? (
        <Spinner />
      ) : active.length === 0 ? (
        <p className="muted">{t('dashboard.noActive')}</p>
      ) : (
        <ul className="deadline-list">
          {active.slice(0, 5).map((a) => (
            <li key={a.id}>
              <Link to={`/student/assignments/${a.id}`}>{a.title}</Link>
              <span className="muted small">
                {a.subjectName} · {formatDateTime(a.dueAtUtc)}
                {a.bestScore != null && ` · ${t('dashboard.best', { score: a.bestScore, max: a.maxScore })}`}
              </span>
            </li>
          ))}
        </ul>
      )}
      <Link to="/student/assignments" className="btn btn--ghost btn--sm">
        {t('dashboard.allAssignments')}
      </Link>
    </section>
  )
}
