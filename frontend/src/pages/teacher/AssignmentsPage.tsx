import { Link, useSearchParams } from 'react-router'
import { Alert, Badge, EmptyState, PageHeader, Spinner } from '../../components/ui'
import { useAsync } from '../../hooks/useAsync'
import { assignmentsService, subjectsService } from '../../services/teachingService'
import type { AssignmentStatus } from '../../types/api'
import { difficultyLabels, languageLabels, statusLabels, statusTone } from '../../types/labels'
import { formatDateTime } from '../../utils/format'

export function AssignmentsPage() {
  const [params, setParams] = useSearchParams()
  const subjectId = params.get('subjectId') ?? ''
  const status = (params.get('status') ?? '') as AssignmentStatus | ''

  const subjects = useAsync(() => subjectsService.list(), [])
  const assignments = useAsync(() => assignmentsService.list({ subjectId, status }), [subjectId, status])

  const setFilter = (key: string, value: string) => {
    const next = new URLSearchParams(params)
    if (value) next.set(key, value)
    else next.delete(key)
    setParams(next, { replace: true })
  }

  const noSubjects = subjects.data?.length === 0

  return (
    <>
      <PageHeader
        title="Topshiriqlar"
        actions={
          !noSubjects && (
            <Link to={`/teacher/assignments/new${subjectId ? `?subjectId=${subjectId}` : ''}`} className="btn btn--primary">
              + Topshiriq yaratish
            </Link>
          )
        }
      />

      <div className="toolbar">
        <select value={subjectId} onChange={(e) => setFilter('subjectId', e.target.value)} aria-label="Fan">
          <option value="">Barcha fanlar</option>
          {subjects.data?.map((s) => (
            <option key={s.id} value={s.id}>
              {s.code} · {s.name}
            </option>
          ))}
        </select>
        <select value={status} onChange={(e) => setFilter('status', e.target.value)} aria-label="Holat">
          <option value="">Barcha holatlar</option>
          {(Object.keys(statusLabels) as AssignmentStatus[]).map((s) => (
            <option key={s} value={s}>
              {statusLabels[s]}
            </option>
          ))}
        </select>
      </div>

      <Alert>{assignments.error ?? subjects.error}</Alert>

      {noSubjects ? (
        <EmptyState title="Avval fan qo‘shing">
          <Link to="/teacher/subjects" className="btn btn--primary">
            Fanlar sahifasiga o‘tish
          </Link>
        </EmptyState>
      ) : assignments.loading ? (
        <Spinner />
      ) : assignments.data?.length === 0 ? (
        <EmptyState title="Topshiriq topilmadi" />
      ) : (
        <div className="table-wrap">
          <table className="table">
            <thead>
              <tr>
                <th>Nomi</th>
                <th>Fan</th>
                <th>Til · qiyinlik</th>
                <th>Muddat</th>
                <th>Testlar</th>
                <th>Guruhlar</th>
                <th>Holat</th>
              </tr>
            </thead>
            <tbody>
              {assignments.data?.map((a) => (
                <tr key={a.id}>
                  <td data-label="Nomi">
                    <Link to={`/teacher/assignments/${a.id}`}>
                      <strong>{a.title}</strong>
                    </Link>
                  </td>
                  <td data-label="Fan">{a.subjectName}</td>
                  <td data-label="Til · qiyinlik">
                    {languageLabels[a.language]} · {difficultyLabels[a.difficulty]}
                  </td>
                  <td data-label="Muddat">{formatDateTime(a.dueAtUtc)}</td>
                  <td data-label="Testlar">
                    {a.testCaseCount}
                    {a.hiddenTestCaseCount > 0 && <span className="muted"> ({a.hiddenTestCaseCount} yashirin)</span>}
                  </td>
                  <td data-label="Guruhlar">{a.groups.map((g) => g.groupName).join(', ') || '—'}</td>
                  <td data-label="Holat">
                    <Badge tone={statusTone[a.status]}>{statusLabels[a.status]}</Badge>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </>
  )
}
