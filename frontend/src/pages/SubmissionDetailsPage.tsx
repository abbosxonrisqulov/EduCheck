import { useCallback } from 'react'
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
  const { id = '' } = useParams()
  const { user } = useAuth()
  const submission = useAsync(() => submissionsService.get(id), [id])
  const s = submission.data
  const pending = s?.status === 'Pending' || s?.status === 'Running'
  const reload = useCallback(() => submission.reload(), [submission])
  usePolling(reload, pending)

  if (submission.loading && !s) return <Spinner />
  if (submission.error || !s) return <Alert>{submission.error ?? 'Urinish topilmadi'}</Alert>

  const back =
    user?.role === 'Student'
      ? { to: `/student/assignments/${s.assignmentId}`, label: '← Topshiriqqa qaytish' }
      : { to: `/teacher/assignments/${s.assignmentId}`, label: '← Topshiriqqa qaytish' }

  return (
    <>
      <p className="breadcrumbs">
        <Link to={back.to}>{back.label}</Link>
      </p>
      <PageHeader
        title={`${s.assignmentTitle}: ${s.attemptNumber}-urinish`}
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
          Urinish tekshirish navbatida. Natija tayyor bo‘lganda sahifa avtomatik yangilanadi.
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
              Ball{s.grade.overrideScore != null && ` (o‘qituvchi o‘zgartirgan, avtomatik: ${s.grade.autoScore})`}
            </span>
          </div>
          <div className="stat">
            <span className="stat__value">
              {s.grade.passedTests} <span className="muted small">/ {s.grade.totalTests}</span>
            </span>
            <span className="stat__label">O‘tgan testlar</span>
          </div>
        </div>
      )}
      {s.grade?.teacherComment && user?.role === 'Student' && <Alert kind="info">O‘qituvchi izohi: {s.grade.teacherComment}</Alert>}
      {user?.role !== 'Student' && <TeacherGradePanel key={s.grade?.gradedAtUtc ?? s.status} submission={s} onChanged={submission.setData} />}

      {s.results.length > 0 && (
        <section className="card">
          <h2>Test natijalari</h2>
          <div className="table-wrap">
            <table className="table">
              <thead>
                <tr>
                  <th>#</th>
                  <th>Natija</th>
                  <th>Vaqt</th>
                  <th>Kirish</th>
                  <th>Kutilgan</th>
                  <th>Dastur chiqishi</th>
                </tr>
              </thead>
              <tbody>
                {s.results.map((r) => (
                  <tr key={r.orderIndex}>
                    <td data-label="#">
                      {r.orderIndex} {r.isHidden && <Badge tone="amber">yashirin</Badge>}
                    </td>
                    <td data-label="Natija">
                      <Badge tone={r.status === 'Passed' ? 'green' : 'red'}>{testResultLabels[r.status]}</Badge>
                    </td>
                    <td data-label="Vaqt">{r.executionTimeMs != null ? `${r.executionTimeMs} ms` : '—'}</td>
                    {r.input === null ? (
                      <td colSpan={3} className="muted small">
                        Yashirin test ma’lumotlari ko‘rsatilmaydi
                      </td>
                    ) : (
                      <>
                        <td data-label="Kirish">
                          <pre className="io">{r.input}</pre>
                        </td>
                        <td data-label="Kutilgan">
                          <pre className="io">{r.expectedOutput}</pre>
                        </td>
                        <td data-label="Chiqish">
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
        <h2>Yuborilgan kod</h2>
        <LazyCodeEditor value={s.sourceCode} language={monacoLanguage[s.language]} readOnly height={360} />
      </section>
    </>
  )
}
