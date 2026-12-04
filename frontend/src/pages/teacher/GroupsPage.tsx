import { useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { Alert, Badge, EmptyState, PageHeader, Spinner } from '../../components/ui'
import { useAsync } from '../../hooks/useAsync'
import { useAuth } from '../../hooks/useAuth'
import { groupsService } from '../../services/teachingService'
import { GroupModal } from './GroupForm'

export function GroupsPage() {
  const { user } = useAuth()
  const navigate = useNavigate()
  const groups = useAsync(() => groupsService.list(), [])
  const [creating, setCreating] = useState(false)
  const [onlyMine, setOnlyMine] = useState(user?.role === 'Teacher')

  const visible = groups.data?.filter((g) => !onlyMine || g.curatorId === user?.id) ?? []

  return (
    <>
      <PageHeader
        title="Guruhlar"
        subtitle="Topshiriqlar guruhlarga beriladi. Talabalarni guruh kuratori qo‘shadi."
        actions={
          <button type="button" className="btn btn--primary" onClick={() => setCreating(true)}>
            + Guruh qo‘shish
          </button>
        }
      />
      {user?.role === 'Teacher' && (
        <div className="toolbar">
          <label className="checkbox">
            <input type="checkbox" checked={onlyMine} onChange={(e) => setOnlyMine(e.target.checked)} /> Faqat men kurator
            bo‘lgan guruhlar
          </label>
        </div>
      )}
      <Alert>{groups.error}</Alert>

      {groups.loading ? (
        <Spinner />
      ) : visible.length === 0 ? (
        <EmptyState title="Guruh topilmadi" />
      ) : (
        <div className="table-wrap">
          <table className="table">
            <thead>
              <tr>
                <th>Nomi</th>
                <th>O‘quv yili</th>
                <th>Kurator</th>
                <th>Talabalar</th>
              </tr>
            </thead>
            <tbody>
              {visible.map((g) => (
                <tr key={g.id}>
                  <td data-label="Nomi">
                    <Link to={`/teacher/groups/${g.id}`}>
                      <strong>{g.name}</strong>
                    </Link>
                    {g.description && <div className="muted small">{g.description}</div>}
                  </td>
                  <td data-label="O‘quv yili">{g.academicYear ?? '—'}</td>
                  <td data-label="Kurator">
                    {g.curatorName ?? '—'} {g.curatorId === user?.id && <Badge tone="blue">siz</Badge>}
                  </td>
                  <td data-label="Talabalar">{g.memberCount}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {creating && (
        <GroupModal
          group={null}
          isAdmin={user?.role === 'Admin'}
          onClose={() => setCreating(false)}
          onSaved={(g) => navigate(`/teacher/groups/${g.id}`)}
        />
      )}
    </>
  )
}
