import { useState } from 'react'
import { Link } from 'react-router'
import { Alert, Badge, EmptyState, PageHeader, Spinner } from '../../components/ui'
import { useAsync } from '../../hooks/useAsync'
import { studentService } from '../../services/studentService'
import type { StudentAssignment } from '../../types/api'
import { difficultyLabels, languageLabels, submissionStatusLabels, submissionStatusTone } from '../../types/labels'
import { formatDateTime } from '../../utils/format'
import { isActive } from '../../utils/studentAssignments'

type Filter = 'active' | 'all'

export function MyAssignmentsPage() {
  const assignments = useAsync(() => studentService.listAssignments(), [])
  const [filter, setFilter] = useState<Filter>('active')
  const visible = assignments.data?.filter((a) => filter === 'all' || isActive(a)) ?? []

  return (
    <>
      <PageHeader title="Topshiriqlarim" subtitle="Guruhingizga berilgan topshiriqlar" />
      <div className="toolbar">
        <select value={filter} onChange={(e) => setFilter(e.target.value as Filter)} aria-label="Filtr">
          <option value="active">Faol (muddati o‘tmagan)</option>
          <option value="all">Hammasi</option>
        </select>
      </div>
      <Alert>{assignments.error}</Alert>
      {assignments.loading ? (
        <Spinner />
      ) : visible.length === 0 ? (
        <EmptyState title={filter === 'active' ? 'Faol topshiriq yo‘q' : 'Sizga hali topshiriq berilmagan'}>
          <p className="muted">O‘qituvchingiz sizni guruhga qo‘shib, topshiriqni e’lon qilgach shu yerda ko‘rinadi.</p>
        </EmptyState>
      ) : (
        <div className="cards">
          {visible.map((a) => (
            <AssignmentCard key={a.id} a={a} />
          ))}
        </div>
      )}
    </>
  )
}

function AssignmentCard({ a }: { a: StudentAssignment }) {
  const active = isActive(a)
  return (
    <article className="card subject-card">
      <div className="subject-card__head">
        <span className="muted small">{a.subjectName}</span>
        <h2>
          <Link to={`/student/assignments/${a.id}`}>{a.title}</Link>
        </h2>
      </div>
      <p className="small">
        {languageLabels[a.language]} · {difficultyLabels[a.difficulty]} · {a.maxScore} ball
      </p>
      <dl className="meta">
        <dt>Muddat</dt>
        <dd>
          {formatDateTime(a.dueAtUtc)} {!active && <Badge tone="amber">{a.status === 'Closed' ? 'Yopilgan' : 'Muddat o‘tgan'}</Badge>}
        </dd>
        <dt>Urinishlar</dt>
        <dd>
          {a.attemptsUsed}
          {a.maxAttempts > 0 ? ` / ${a.maxAttempts}` : ''}
        </dd>
        <dt>Eng yaxshi ball</dt>
        <dd>{a.bestScore ?? '—'}</dd>
        {a.lastSubmissionStatus && (
          <>
            <dt>Oxirgi urinish</dt>
            <dd>
              <Badge tone={submissionStatusTone[a.lastSubmissionStatus]}>{submissionStatusLabels[a.lastSubmissionStatus]}</Badge>
            </dd>
          </>
        )}
      </dl>
      <div className="card__actions">
        <Link to={`/student/assignments/${a.id}`} className="btn btn--primary btn--sm">
          {active ? 'Yechish' : 'Ko‘rish'}
        </Link>
      </div>
    </article>
  )
}
