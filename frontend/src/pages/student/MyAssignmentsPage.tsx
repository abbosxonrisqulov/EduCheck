import { useState } from 'react'
import { useTranslation } from 'react-i18next'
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
  const { t } = useTranslation()
  const assignments = useAsync(() => studentService.listAssignments(), [])
  const [filter, setFilter] = useState<Filter>('active')
  const visible = assignments.data?.filter((a) => filter === 'all' || isActive(a)) ?? []

  return (
    <>
      <PageHeader title={t('myAssignments.title')} subtitle={t('myAssignments.subtitle')} />
      <div className="toolbar">
        <select value={filter} onChange={(e) => setFilter(e.target.value as Filter)} aria-label={t('myAssignments.filter')}>
          <option value="active">{t('myAssignments.active')}</option>
          <option value="all">{t('myAssignments.all')}</option>
        </select>
      </div>
      <Alert>{assignments.error}</Alert>
      {assignments.loading ? (
        <Spinner />
      ) : visible.length === 0 ? (
        <EmptyState title={t(filter === 'active' ? 'myAssignments.emptyActive' : 'myAssignments.emptyAll')}>
          <p className="muted">{t('myAssignments.emptyHint')}</p>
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
  const { t } = useTranslation()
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
        {languageLabels[a.language]} · {difficultyLabels[a.difficulty]} · {a.maxScore} {t('common.points')}
      </p>
      <dl className="meta">
        <dt>{t('myAssignments.due')}</dt>
        <dd>
          {formatDateTime(a.dueAtUtc)} {!active && <Badge tone="amber">{t(a.status === 'Closed' ? 'myAssignments.closed' : 'myAssignments.overdue')}</Badge>}
        </dd>
        <dt>{t('myAssignments.attempts')}</dt>
        <dd>
          {a.attemptsUsed}
          {a.maxAttempts > 0 ? ` / ${a.maxAttempts}` : ''}
        </dd>
        <dt>{t('myAssignments.bestScore')}</dt>
        <dd>{a.bestScore ?? '—'}</dd>
        {a.lastSubmissionStatus && (
          <>
            <dt>{t('myAssignments.lastAttempt')}</dt>
            <dd>
              <Badge tone={submissionStatusTone[a.lastSubmissionStatus]}>{submissionStatusLabels[a.lastSubmissionStatus]}</Badge>
            </dd>
          </>
        )}
      </dl>
      <div className="card__actions">
        <Link to={`/student/assignments/${a.id}`} className="btn btn--primary btn--sm">
          {t(active ? 'myAssignments.solve' : 'myAssignments.view')}
        </Link>
      </div>
    </article>
  )
}
