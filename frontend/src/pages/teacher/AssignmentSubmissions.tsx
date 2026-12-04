import { Link } from 'react-router'
import { Alert, Badge, EmptyState, Spinner } from '../../components/ui'
import { useAsync } from '../../hooks/useAsync'
import { submissionsService } from '../../services/studentService'
import { submissionStatusLabels, submissionStatusTone } from '../../types/labels'
import { formatDateTime } from '../../utils/format'

/** O'qituvchi uchun: topshiriqqa yuborilgan barcha urinishlar. */
export function AssignmentSubmissions({ assignmentId }: { assignmentId: string }) {
  const items = useAsync(() => submissionsService.listForAssignment(assignmentId), [assignmentId])

  return (
    <section className="card">
      <div className="section-head">
        <h2>Urinishlar {items.data && `(${items.data.length})`}</h2>
        <button type="button" className="btn btn--ghost btn--sm" onClick={items.reload}>
          Yangilash
        </button>
      </div>
      <Alert>{items.error}</Alert>
      {items.loading && !items.data ? (
        <Spinner />
      ) : !items.data?.length ? (
        <EmptyState title="Hali urinish yo‘q" />
      ) : (
        <div className="table-wrap">
          <table className="table">
            <thead>
              <tr>
                <th>Talaba</th>
                <th>#</th>
                <th>Yuborilgan</th>
                <th>Holat</th>
                <th>Testlar</th>
                <th>Ball</th>
                <th aria-label="Batafsil" />
              </tr>
            </thead>
            <tbody>
              {items.data.map((s) => (
                <tr key={s.id}>
                  <td data-label="Talaba">
                    {s.studentName}
                    <div className="muted small">{s.studentEmail}</div>
                  </td>
                  <td data-label="#">{s.attemptNumber}</td>
                  <td data-label="Yuborilgan">{formatDateTime(s.submittedAtUtc)}</td>
                  <td data-label="Holat">
                    <Badge tone={submissionStatusTone[s.status]}>{submissionStatusLabels[s.status]}</Badge>
                  </td>
                  <td data-label="Testlar">{s.totalTests != null ? `${s.passedTests} / ${s.totalTests}` : '—'}</td>
                  <td data-label="Ball">{s.score ?? '—'}</td>
                  <td className="table__actions">
                    <Link to={`/submissions/${s.id}`} className="btn btn--ghost btn--sm">
                      Ko‘rish
                    </Link>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  )
}
