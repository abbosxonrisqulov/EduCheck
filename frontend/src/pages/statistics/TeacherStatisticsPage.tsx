import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useSearchParams } from 'react-router'
import { Alert, EmptyState, PageHeader, Spinner } from '../../components/ui'
import { useAsync } from '../../hooks/useAsync'
import { useAuth } from '../../hooks/useAuth'
import { getErrorMessage } from '../../services/apiClient'
import { statisticsService } from '../../services/statisticsService'
import { assignmentsService, groupsService, subjectsService } from '../../services/teachingService'
import type { ReportFormat } from '../../types/api'
import { testResultLabels } from '../../types/labels'
import { formatDateTime } from '../../utils/format'
import { BarList, DailyChart } from './charts'
import { fmt, toneFor } from './format'
import { StatCards } from './StatCards'

/** O'qituvchi va administrator: umumiy ko'rsatkichlar, guruh reytingi va topshiriq statistikasi (Excel/PDF eksport bilan). */
export function TeacherStatisticsPage() {
  const { t } = useTranslation()
  const { user } = useAuth()
  const [params, setParams] = useSearchParams()
  const groupId = params.get('group') ?? ''
  const subjectId = params.get('subject') ?? ''
  const assignmentId = params.get('assignment') ?? ''

  const select = (key: string, value: string) => {
    const next = new URLSearchParams(params)
    if (value) next.set(key, value)
    else next.delete(key)
    setParams(next, { replace: true })
  }

  return (
    <>
      <PageHeader title={t('stats.title')} />
      {user?.role === 'Admin' && <OverviewSection />}
      <GroupRatingSection groupId={groupId} subjectId={subjectId} onSelect={select} />
      <AssignmentSection assignmentId={assignmentId} onSelect={select} />
    </>
  )
}

function ExportButtons({ onExport }: { onExport: (format: ReportFormat) => Promise<void> }) {
  const { t } = useTranslation()
  const [busy, setBusy] = useState<ReportFormat | null>(null)
  const [error, setError] = useState<string | null>(null)
  const run = async (format: ReportFormat) => {
    setBusy(format)
    setError(null)
    try {
      await onExport(format)
    } catch (e) {
      setError(getErrorMessage(e))
    } finally {
      setBusy(null)
    }
  }
  return (
    <span className="export-buttons">
      <button type="button" className="btn btn--ghost btn--sm" disabled={busy !== null} onClick={() => run('xlsx')}>
        ⬇ {busy === 'xlsx' ? t('common.downloading') : t('common.exportExcel')}
      </button>
      <button type="button" className="btn btn--ghost btn--sm" disabled={busy !== null} onClick={() => run('pdf')}>
        ⬇ {busy === 'pdf' ? t('common.downloading') : t('common.exportPdf')}
      </button>
      {error && <span className="error small">{error}</span>}
    </span>
  )
}

function OverviewSection() {
  const { t } = useTranslation()
  const overview = useAsync(() => statisticsService.overview(), [])
  const o = overview.data
  if (overview.error) return <Alert>{overview.error}</Alert>
  if (!o) return <Spinner />
  return (
    <section className="card">
      <h2>{t('stats.overview')}</h2>
      <StatCards
        items={[
          { label: t('stats.students'), value: o.students },
          { label: t('stats.teachers'), value: o.teachers },
          { label: t('stats.publishedAssignments'), value: o.publishedAssignments },
          { label: t('stats.totalSubmissions'), value: o.totalSubmissions },
          { label: t('stats.last7Days'), value: o.submissionsLast7Days },
          { label: t('stats.queue'), value: o.queueLength },
          { label: t('stats.aiRequests'), value: o.aiRequestsLast7Days },
          { label: t('stats.averageScore'), value: fmt(o.averageScorePercent, '%') },
        ]}
      />
      <h3>{t('stats.perDay')}</h3>
      <DailyChart days={o.submissionsPerDay} />
    </section>
  )
}

function GroupRatingSection({ groupId, subjectId, onSelect }: { groupId: string; subjectId: string; onSelect: (k: string, v: string) => void }) {
  const { t } = useTranslation()
  const groups = useAsync(() => groupsService.list(), [])
  const subjects = useAsync(() => subjectsService.list(), [])
  const rating = useAsync(
    () => (groupId ? statisticsService.groupRating(groupId, subjectId || undefined) : Promise.resolve(null)),
    [groupId, subjectId],
  )
  const r = rating.data

  return (
    <section className="card">
      <div className="card__header">
        <h2>{t('stats.groupRating')}</h2>
        {r && r.rows.length > 0 && (
          <ExportButtons onExport={(f) => statisticsService.exportGroupRating(groupId, f, subjectId || undefined)} />
        )}
      </div>
      <div className="toolbar">
        <select value={groupId} onChange={(e) => onSelect('group', e.target.value)} aria-label={t('stats.selectGroup')}>
          <option value="">{t('stats.selectGroup')}</option>
          {groups.data?.map((g) => (
            <option key={g.id} value={g.id}>
              {g.name}
            </option>
          ))}
        </select>
        <select value={subjectId} onChange={(e) => onSelect('subject', e.target.value)} aria-label={t('stats.allSubjects')}>
          <option value="">{t('stats.allSubjects')}</option>
          {subjects.data?.map((s) => (
            <option key={s.id} value={s.id}>
              {s.name}
            </option>
          ))}
        </select>
      </div>
      <Alert>{rating.error}</Alert>
      {!groupId ? null : rating.loading && !r ? (
        <Spinner />
      ) : !r ? null : r.rows.length === 0 ? (
        <EmptyState title={t('stats.noStudents')} />
      ) : r.assignments.length === 0 ? (
        <EmptyState title={t('stats.noAssignments')} />
      ) : (
        <div className="table-wrap">
          <table className="table">
            <thead>
              <tr>
                <th>{t('stats.place')}</th>
                <th>{t('stats.student')}</th>
                {r.assignments.map((a) => (
                  <th key={a.id} className="num" title={a.subjectName}>
                    {a.title} <span className="muted small">/{a.maxScore}</span>
                  </th>
                ))}
                <th className="num">{t('stats.total')}</th>
                <th className="num">%</th>
              </tr>
            </thead>
            <tbody>
              {r.rows.map((row) => (
                <tr key={row.studentId} className={row.rank === 1 ? 'rank-1' : undefined}>
                  <td data-label={t('stats.place')}>{row.rank}</td>
                  <td data-label={t('stats.student')}>{row.fullName}</td>
                  {row.scores.map((score, i) => (
                    <td key={r.assignments[i].id} className="num" data-label={r.assignments[i].title}>
                      {fmt(score)}
                    </td>
                  ))}
                  <td className="num" data-label={t('stats.total')}>
                    <strong>{fmt(row.total)}</strong> <span className="muted small">/ {fmt(r.maxTotal)}</span>
                  </td>
                  <td className="num" data-label="%">
                    {fmt(row.percent, '%')}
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

function AssignmentSection({ assignmentId, onSelect }: { assignmentId: string; onSelect: (k: string, v: string) => void }) {
  const { t } = useTranslation()
  const assignments = useAsync(() => assignmentsService.list(), [])
  const stats = useAsync(() => (assignmentId ? statisticsService.assignment(assignmentId) : Promise.resolve(null)), [assignmentId])
  const grades = useAsync(() => (assignmentId ? statisticsService.assignmentGrades(assignmentId) : Promise.resolve(null)), [assignmentId])
  const s = stats.data
  const options = assignments.data?.filter((a) => a.status !== 'Draft') ?? []

  return (
    <section className="card">
      <div className="card__header">
        <h2>{t('stats.assignmentStats')}</h2>
        {grades.data && grades.data.rows.length > 0 && (
          <ExportButtons onExport={(f) => statisticsService.exportAssignmentGrades(assignmentId, f)} />
        )}
      </div>
      <div className="toolbar">
        <select value={assignmentId} onChange={(e) => onSelect('assignment', e.target.value)} aria-label={t('stats.selectAssignment')}>
          <option value="">{t('stats.selectAssignment')}</option>
          {options.map((a) => (
            <option key={a.id} value={a.id}>
              {a.subjectName}: {a.title}
            </option>
          ))}
        </select>
      </div>
      <Alert>{stats.error ?? grades.error}</Alert>
      {!assignmentId ? null : stats.loading && !s ? (
        <Spinner />
      ) : !s ? null : (
        <>
          <StatCards
            items={[
              { label: t('stats.assigned'), value: s.assignedStudents },
              { label: t('stats.submitted'), value: s.submittedStudents },
              { label: t('stats.submissions'), value: s.totalSubmissions },
              { label: t('stats.average'), value: `${fmt(s.averageScore)} / ${s.maxScore}` },
              { label: t('stats.median'), value: fmt(s.medianScore) },
              { label: t('stats.highest'), value: fmt(s.highestScore) },
              { label: t('stats.lowest'), value: fmt(s.lowestScore) },
              { label: t('stats.fullScore'), value: s.fullScoreCount },
            ]}
          />
          <div className="grid-cards">
            <div>
              <h3>{t('stats.distribution')}</h3>
              <BarList
                items={s.scoreDistribution.map((b) => ({ label: b.label, value: b.count }))}
                max={Math.max(1, ...s.scoreDistribution.map((b) => b.count))}
              />
            </div>
            <div>
              <h3>{t('stats.testPassRate')}</h3>
              {s.tests.length === 0 ? (
                <p className="muted">{t('stats.noData')}</p>
              ) : (
                <BarList
                  items={s.tests.map((x) => ({
                    label: `${t('stats.test')} ${x.orderIndex}${x.isHidden ? ' 🔒' : ''}`,
                    value: x.passRate,
                    tone: toneFor(x.passRate),
                  }))}
                  max={100}
                  format={(v) => `${v}%`}
                />
              )}
            </div>
            <div>
              <h3>{t('stats.failureReasons')}</h3>
              {s.failureReasons.length === 0 ? (
                <p className="muted">{t('stats.noData')}</p>
              ) : (
                <BarList
                  items={s.failureReasons.map((f) => ({ label: testResultLabels[f.status], value: f.count, tone: 'bad' as const }))}
                  max={Math.max(...s.failureReasons.map((f) => f.count))}
                />
              )}
            </div>
          </div>

          <h3 className="mt">{t('stats.gradeSheet')}</h3>
          {grades.data && (
            <div className="table-wrap">
              <table className="table">
                <thead>
                  <tr>
                    <th>{t('stats.student')}</th>
                    <th>{t('stats.groupsCol')}</th>
                    <th className="num">{t('stats.attempts')}</th>
                    <th className="num">{t('stats.bestScore')}</th>
                    <th>{t('stats.lastSubmitted')}</th>
                  </tr>
                </thead>
                <tbody>
                  {grades.data.rows.map((row) => (
                    <tr key={row.studentId}>
                      <td data-label={t('stats.student')}>
                        {row.bestSubmissionId ? <Link to={`/submissions/${row.bestSubmissionId}`}>{row.fullName}</Link> : row.fullName}
                        <div className="muted small">{row.email}</div>
                      </td>
                      <td data-label={t('stats.groupsCol')}>{row.groups}</td>
                      <td className="num" data-label={t('stats.attempts')}>
                        {row.attempts}
                      </td>
                      <td className="num" data-label={t('stats.bestScore')}>
                        {row.bestScore == null ? '—' : `${fmt(row.bestScore)} / ${row.maxScore}`}
                      </td>
                      <td data-label={t('stats.lastSubmitted')}>{formatDateTime(row.lastSubmittedAtUtc)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </>
      )}
    </section>
  )
}
