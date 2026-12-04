import { useCallback } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useParams } from 'react-router'
import { LazyCodeEditor } from '../components/LazyCodeEditor'
import { Alert, Badge, PageHeader, Spinner } from '../components/ui'
import { useAsync } from '../hooks/useAsync'
import { useAuth } from '../hooks/useAuth'
import { usePolling } from '../hooks/usePolling'
import { submissionsService } from '../services/studentService'
import { languageLabels, monacoLanguage, submissionStatusLabels, submissionStatusTone, testResultLabels } from '../types/labels'
import { formatDateTime } from '../utils/format'
import { AiFeedbackPanel } from './AiFeedbackPanel'
import { TeacherGradePanel } from './TeacherGradePanel'

/** Bitta urinish: talaba o'zinikini, o'qituvchi o'z fanidagilarni ko'radi. */
export function SubmissionDetailsPage() {
  const { t } = useTranslation()
  const { id = '' } = useParams()
  const { user } = useAuth()
  const submission = useAsync(() => submissionsService.get(id), [id])
  const s = submission.data
  const pending = s?.status === 'Pending' || s?.status === 'Running'
  const reload = useCallback(() => submission.reload(), [submission])
  usePolling(reload, pending)

  if (submission.loading && !s) return <Spinner />
  if (submission.error || !s) return <Alert>{submission.error ?? t('submission.notFound')}</Alert>

  const back =
    user?.role === 'Student'
      ? { to: `/student/assignments/${s.assignmentId}`, label: t('submission.backToAssignment') }
      : { to: `/teacher/assignments/${s.assignmentId}`, label: t('submission.backToAssignment') }

  return (
    <>
      <p className="breadcrumbs">
        <Link to={back.to}>{back.label}</Link>
      </p>
      <PageHeader
        title={t('submission.title', { title: s.assignmentTitle, attempt: s.attemptNumber })}
        subtitle={
          <>
            {user?.role !== 'Student' && <>{s.studentName} · </>}
            {languageLabels[s.language]} · {formatDateTime(s.submittedAtUtc)} ·{' '}
            <Badge tone={submissionStatusTone[s.status]}>{submissionStatusLabels[s.status]}</Badge>
          </>
        }
      />

      {pending && (
        <Alert kind="info">
          {t('submission.queued')}
        </Alert>
      )}
      {s.errorMessage && <Alert>{s.errorMessage}</Alert>}

      {s.grade && (
        <div className="stats">
          <div className="stat">
            <span className="stat__value">
              {s.grade.finalScore} <span className="muted small">/ {s.grade.maxScore}</span>
            </span>
            <span className="stat__label">
              {t('submission.score')}
              {s.grade.overrideScore != null && t('submission.overridden', { auto: s.grade.autoScore })}
            </span>
          </div>
          <div className="stat">
            <span className="stat__value">
              {s.grade.passedTests} <span className="muted small">/ {s.grade.totalTests}</span>
            </span>
            <span className="stat__label">{t('submission.passedTests')}</span>
          </div>
        </div>
      )}
      {s.grade?.teacherComment && user?.role === 'Student' && <Alert kind="info">{t('submission.teacherComment', { comment: s.grade.teacherComment })}</Alert>}
      {user?.role !== 'Student' && <TeacherGradePanel key={s.grade?.gradedAtUtc ?? s.status} submission={s} onChanged={submission.setData} />}

      {s.results.length > 0 && (
        <section className="card">
          <h2>{t('submission.results')}</h2>
          <div className="table-wrap">
            <table className="table">
              <thead>
                <tr>
                  <th>#</th>
                  <th>{t('submission.result')}</th>
                  <th>{t('submission.time')}</th>
                  <th>{t('submission.input')}</th>
                  <th>{t('submission.expected')}</th>
                  <th>{t('submission.output')}</th>
                </tr>
              </thead>
              <tbody>
                {s.results.map((r) => (
                  <tr key={r.orderIndex}>
                    <td data-label="#">
                      {r.orderIndex} {r.isHidden && <Badge tone="amber">{t('submission.hidden')}</Badge>}
                    </td>
                    <td data-label={t('submission.result')}>
                      <Badge tone={r.status === 'Passed' ? 'green' : 'red'}>{testResultLabels[r.status]}</Badge>
                    </td>
                    <td data-label={t('submission.time')}>{r.executionTimeMs != null ? `${r.executionTimeMs} ms` : '—'}</td>
                    {r.input === null ? (
                      <td colSpan={3} className="muted small">
                        {t('submission.hiddenData')}
                      </td>
                    ) : (
                      <>
                        <td data-label={t('submission.input')}>
                          <pre className="io">{r.input}</pre>
                        </td>
                        <td data-label={t('submission.expected')}>
                          <pre className="io">{r.expectedOutput}</pre>
                        </td>
                        <td data-label={t('submission.output')}>
                          <pre className="io">{r.actualOutput}</pre>
                          {r.errorOutput && <pre className="io io--error">{r.errorOutput}</pre>}
                        </td>
                      </>
                    )}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>
      )}

      {s.status === 'Completed' && <AiFeedbackPanel submissionId={s.id} submissionStatus={s.status} />}

      <section className="card">
        <h2>{t('submission.code')}</h2>
        <LazyCodeEditor value={s.sourceCode} language={monacoLanguage[s.language]} readOnly height={360} />
      </section>
    </>
  )
}
