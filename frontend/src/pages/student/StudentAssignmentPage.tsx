import { useCallback, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useParams } from 'react-router'
import { LazyCodeEditor } from '../../components/LazyCodeEditor'
import { Alert, Badge, EmptyState, Spinner } from '../../components/ui'
import { useAsync } from '../../hooks/useAsync'
import { useAuth } from '../../hooks/useAuth'
import { usePolling } from '../../hooks/usePolling'
import { getErrorMessage } from '../../services/apiClient'
import { studentService } from '../../services/studentService'
import type { StudentAssignmentDetails, SubmissionSummary } from '../../types/api'
import {
  difficultyLabels,
  languageLabels,
  monacoLanguage,
  starterCode,
  submissionStatusLabels,
  submissionStatusTone,
} from '../../types/labels'
import { formatDateTime } from '../../utils/format'
import { RunPanel } from './RunPanel'

const MAX_SOURCE = 65536

export function StudentAssignmentPage() {
  const { t } = useTranslation()
  const { id = '' } = useParams()
  const details = useAsync(() => studentService.getAssignment(id), [id])

  if (details.loading && !details.data) return <Spinner />
  if (details.error || !details.data) return <Alert>{details.error ?? t('workspace.notFound')}</Alert>
  return <Workspace key={id} details={details.data} reload={details.reload} />
}

function Workspace({ details, reload }: { details: StudentAssignmentDetails; reload: () => void }) {
  const { t } = useTranslation()
  const { user } = useAuth()
  const a = details.assignment
  // Qoralama brauzerda saqlanadi: sahifa yopilsa ham yozilgan kod yo'qolmaydi.
  const draftKey = `educheck.draft.${user?.id}.${a.id}`
  const [code, setCode] = useState(() => localStorage.getItem(draftKey) ?? starterCode[a.language])
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const submissions = useAsync(() => studentService.listSubmissions(a.id), [a.id])

  const changeCode = (value: string) => {
    setCode(value)
    localStorage.setItem(draftKey, value)
  }

  const pending = submissions.data?.some((s) => s.status === 'Pending' || s.status === 'Running') ?? false
  const refresh = useCallback(() => submissions.reload(), [submissions])
  usePolling(refresh, pending)

  const submit = async () => {
    setError(null)
    setNotice(null)
    if (!code.trim()) return setError(t('workspace.emptyCode'))
    if (code.length > MAX_SOURCE) return setError(t('workspace.tooLarge'))
    setBusy(true)
    try {
      const created = await studentService.submit(a.id, code)
      setNotice(t('workspace.submitted', { attempt: created.attemptNumber }))
      submissions.reload()
      reload()
    } catch (e) {
      setError(getErrorMessage(e))
    } finally {
      setBusy(false)
    }
  }

  return (
    <>
      <p className="breadcrumbs">
        <Link to="/student/assignments">{t('workspace.back')}</Link>
      </p>
      <header className="page-header">
        <div>
          <span className="muted small">{a.subjectName}</span>
          <h1>{a.title}</h1>
          <p className="muted">
            {languageLabels[a.language]} · {difficultyLabels[a.difficulty]} · {a.maxScore} {t('common.points')} · {t('workspace.due')}:{' '}
            {formatDateTime(a.dueAtUtc)}
          </p>
        </div>
      </header>

      <div className="workspace">
        <section className="card workspace__task">
          <h2>{t('workspace.statement')}</h2>
          <div className="statement">{details.description}</div>
          <dl className="meta">
            <dt>{t('workspace.timeLimit')}</dt>
            <dd>{details.timeLimitMs} ms</dd>
            <dt>{t('workspace.memoryLimit')}</dt>
            <dd>{Math.round(details.memoryLimitKb / 1024)} MB</dd>
            <dt>{t('workspace.attempts')}</dt>
            <dd>
              {a.attemptsUsed}
              {a.maxAttempts > 0 ? ` / ${a.maxAttempts}` : ` (${t('common.unlimited')})`}
            </dd>
          </dl>

          <h2 className="mt">{t('workspace.samples')}</h2>
          {details.sampleTests.map((sample) => (
            <div key={sample.orderIndex} className="sample">
              <div>
                <span className="muted small">{t('workspace.input')}</span>
                <pre className="io io--block">{sample.input || ' '}</pre>
              </div>
              <div>
                <span className="muted small">{t('workspace.output')}</span>
                <pre className="io io--block">{sample.expectedOutput}</pre>
              </div>
            </div>
          ))}
          {details.hiddenTestCount > 0 && (
            <p className="muted small">{t('workspace.hiddenTests', { count: details.hiddenTestCount })}</p>
          )}
        </section>

        <section className="card workspace__editor">
          <div className="section-head">
            <h2>{t('workspace.solution', { language: languageLabels[a.language] })}</h2>
            <button type="button" className="btn btn--ghost btn--sm" onClick={() => changeCode(starterCode[a.language])}>
              {t('workspace.starter')}
            </button>
          </div>
          <LazyCodeEditor value={code} language={monacoLanguage[a.language]} onChange={changeCode} readOnly={!details.canSubmit} />
          <Alert>{error}</Alert>
          <Alert kind="success">{notice}</Alert>
          {!details.canSubmit && <Alert kind="info">{details.cannotSubmitReason}</Alert>}
          <RunPanel assignmentId={a.id} code={code} disabled={a.status !== 'Published'} />
          <div className="form-actions">
            <button type="button" className="btn btn--primary" onClick={submit} disabled={busy || !details.canSubmit}>
              {busy ? t('common.submitting') : t('workspace.submit')}
            </button>
          </div>
        </section>
      </div>

      <section className="card">
        <h2>{t('workspace.myAttempts')}</h2>
        <SubmissionsTable items={submissions.data} loading={submissions.loading} error={submissions.error} />
      </section>
    </>
  )
}

function SubmissionsTable({ items, loading, error }: { items?: SubmissionSummary[]; loading: boolean; error: string | null }) {
  const { t } = useTranslation()
  if (error) return <Alert>{error}</Alert>
  if (loading && !items) return <Spinner />
  if (!items?.length) return <EmptyState title={t('workspace.noAttempts')} />
  return (
    <div className="table-wrap">
      <table className="table">
        <thead>
          <tr>
            <th>#</th>
            <th>{t('workspace.submittedAt')}</th>
            <th>{t('workspace.status')}</th>
            <th>{t('workspace.tests')}</th>
            <th>{t('workspace.score')}</th>
            <th aria-label={t('common.details')} />
          </tr>
        </thead>
        <tbody>
          {items.map((s) => (
            <tr key={s.id}>
              <td data-label="#">{s.attemptNumber}</td>
              <td data-label={t('workspace.submittedAt')}>{formatDateTime(s.submittedAtUtc)}</td>
              <td data-label={t('workspace.status')}>
                <Badge tone={submissionStatusTone[s.status]}>{submissionStatusLabels[s.status]}</Badge>
              </td>
              <td data-label={t('workspace.tests')}>{s.totalTests != null ? `${s.passedTests} / ${s.totalTests}` : '—'}</td>
              <td data-label={t('workspace.score')}>{s.score != null ? `${s.score} / ${s.maxScore}` : '—'}</td>
              <td className="table__actions">
                <Link to={`/submissions/${s.id}`} className="btn btn--ghost btn--sm">
                  {t('common.details')}
                </Link>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
