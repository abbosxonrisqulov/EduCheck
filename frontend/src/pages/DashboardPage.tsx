import { Link } from 'react-router'
import { Alert, PageHeader, Spinner } from '../components/ui'
import { useAsync } from '../hooks/useAsync'
import { useAuth } from '../hooks/useAuth'
import { getHealth } from '../services/healthService'
import { assignmentsService, groupsService, subjectsService } from '../services/teachingService'
import { usersService } from '../services/usersService'
import type { User } from '../types/api'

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
    { label: user.role === 'Admin' ? 'Fanlar' : 'Mening fanlarim', value: subjects.length, to: '/teacher/subjects' },
    { label: 'Guruhlar', value: groups.length, to: '/teacher/groups' },
    { label: 'Topshiriqlar', value: assignments.length, to: '/teacher/assignments' },
    {
      label: 'E’lon qilingan',
      value: assignments.filter((a) => a.status === 'Published').length,
      to: '/teacher/assignments?status=Published',
    },
  ]
  if (user.role === 'Admin') {
    const users = await usersService.list({ pageSize: 1 })
    stats.unshift({ label: 'Foydalanuvchilar', value: users.total, to: '/admin/users' })
  }
  return stats
}

export function DashboardPage() {
  const { user } = useAuth()
  const stats = useAsync(() => loadStats(user!), [user])
  const health = useAsync(() => getHealth(), [])

  return (
    <>
      <PageHeader title={`Xush kelibsiz, ${user!.firstName}!`} subtitle="EduCheck boshqaruv paneli" />

      {user!.role === 'Student' ? (
        <section className="card">
          <h2>Talaba kabineti</h2>
          <p>
            Sizga biriktirilgan topshiriqlar, onlayn kod muharriri va yechim yuborish keyingi bosqichda (6-hafta)
            qo‘shiladi. Hozircha o‘qituvchingiz sizni guruhga qo‘shishini kuting.
          </p>
        </section>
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
        <h2>Backend holati</h2>
        {health.loading && <p>Tekshirilmoqda…</p>}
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
