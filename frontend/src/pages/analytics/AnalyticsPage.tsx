import { useTranslation } from 'react-i18next'
import { Link, useSearchParams } from 'react-router'
import { Alert, Badge, EmptyState, PageHeader, Spinner } from '../../components/ui'
import { useAsync } from '../../hooks/useAsync'
import { analyticsService } from '../../services/featuresService'
import { groupsService, subjectsService } from '../../services/teachingService'
import type { AssignmentDifficulty } from '../../types/api'
import { difficultyLabels, testResultLabels } from '../../types/labels'
import { BarList } from '../statistics/charts'
import { fmt, toneFor } from '../statistics/format'
import { StatCards } from '../statistics/StatCards'

const difficultyTone = { Easy: 'green', Medium: 'amber', Hard: 'red' } as const satisfies Record<AssignmentDifficulty, string>

/** O'qituvchi: mavzular bo'yicha xatolar, topshiriq/test qiyinligi va guruhlarning umumiy natijasi. */
export function AnalyticsPage() {
  const { t } = useTranslation()
  const [params, setParams] = useSearchParams()
  const groupId = params.get('group') ?? ''
  const subjectId = params.get('subject') ?? ''
  const groups = useAsync(() => groupsService.list(), [])
  const subjects = useAsync(() => subjectsService.list(), [])
  const analytics = useAsync(
    () => analyticsService.get({ groupId: groupId || undefined, subjectId: subjectId || undefined }),
    [groupId, subjectId],
  )
  const a = analytics.data

  const select = (key: string, value: string) => {
    const next = new URLSearchParams(params)
    if (value) next.set(key, value)
    else next.delete(key)
    setParams(next, { replace: true })
  }

  return (
    <>
      <PageHeader title={t('analytics.title')} subtitle={t('analytics.subtitle')} />
      <div className="toolbar">
        <select value={groupId} onChange={(e) => select('group', e.target.value)} aria-label={t('analytics.allGroups')}>
          <option value="">{t('analytics.allGroups')}</option>
          {groups.data?.map((g) => (
            <option key={g.id} value={g.id}>
              {g.name}
            </option>
          ))}
        </select>
        <select value={subjectId} onChange={(e) => select('subject', e.target.value)} aria-label={t('stats.allSubjects')}>
          <option value="">{t('stats.allSubjects')}</option>
          {subjects.data?.map((s) => (
            <option key={s.id} value={s.id}>
              {s.name}
            </option>
          ))}
        </select>
      </div>
      <Alert>{analytics.error}</Alert>
      {analytics.loading && !a ? (
        <Spinner />
      ) : !a ? null : a.summary.assignments === 0 ? (
        <EmptyState title={t('analytics.empty')} />
      ) : (
        <>
          <StatCards
            items={[
              { label: t('analytics.assignments'), value: a.summary.assignments },
              { label: t('analytics.students'), value: a.summary.students },
              { label: t('analytics.submissions'), value: a.summary.submissions },
              { label: t('analytics.average'), value: fmt(a.summary.averagePercent, '%') },
              { label: t('analytics.completion'), value: fmt(a.summary.completionRate, '%') },
            ]}
          />

          <section className="card">
            <h2>{t('analytics.topics')}</h2>
            <div className="grid-cards">
              <BarList
                items={a.topics.map((x) => ({
                  label: x.topic ?? t('analytics.noTopic'),
                  value: x.averagePercent ?? 0,
                  tone: toneFor(x.averagePercent ?? 0),
                }))}
                max={100}
                format={(v) => `${v}%`}
              />
              <div className="table-wrap">
                <table className="table">
                  <thead>
                    <tr>
                      <th>{t('analytics.topic')}</th>
                      <th className="num">{t('analytics.assignments')}</th>
                      <th className="num">{t('analytics.failedTests')}</th>
                      <th>{t('analytics.commonError')}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {a.topics.map((x) => (
                      <tr key={x.topic ?? ''}>
                        <td data-label={t('analytics.topic')}>{x.topic ?? <span className="muted">{t('analytics.noTopic')}</span>}</td>
                        <td className="num" data-label={t('analytics.assignments')}>
                          {x.assignments}
                        </td>
                        <td className="num" data-label={t('analytics.failedTests')}>
                          {x.failedTests} <span className="muted small">({fmt(x.failedTestRate, '%')})</span>
                        </td>
                        <td data-label={t('analytics.commonError')}>{x.mostCommonError ? testResultLabels[x.mostCommonError] : '—'}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
            {a.topics.some((x) => x.topic === null) && <p className="muted small mt">{t('analytics.topicHint')}</p>}
          </section>

          <section className="card">
            <h2>{t('analytics.difficulty')}</h2>
            <div className="table-wrap">
              <table className="table">
                <thead>
                  <tr>
                    <th>{t('analytics.assignments')}</th>
                    <th>{t('analytics.declared')}</th>
                    <th>{t('analytics.actual')}</th>
                    <th className="num">{t('analytics.average')}</th>
                    <th className="num">{t('analytics.fullScoreRate')}</th>
                    <th className="num">{t('stats.submitted')}</th>
                    <th className="num">{t('analytics.avgAttempts')}</th>
                  </tr>
                </thead>
                <tbody>
                  {a.assignments.map((x) => (
                    <tr key={x.assignmentId}>
                      <td data-label={t('analytics.assignments')}>
                        <Link to={`/teacher/statistics?assignment=${x.assignmentId}`}>{x.title}</Link>
                        <div className="muted small">
                          {x.subjectName}
                          {x.topic ? ` · ${x.topic}` : ''}
                        </div>
                      </td>
                      <td data-label={t('analytics.declared')}>
                        <Badge tone={difficultyTone[x.declaredDifficulty]}>{difficultyLabels[x.declaredDifficulty]}</Badge>
                      </td>
                      <td data-label={t('analytics.actual')}>
                        {x.actualDifficulty ? (
                          <>
                            <Badge tone={difficultyTone[x.actualDifficulty]}>{difficultyLabels[x.actualDifficulty]}</Badge>
                            {x.actualDifficulty !== x.declaredDifficulty && (
                              <span className="muted small" title={t('analytics.mismatch')}>
                                {' '}
                                ⚠
                              </span>
                            )}
                          </>
                        ) : (
                          '—'
                        )}
                      </td>
                      <td className="num" data-label={t('analytics.average')}>
                        {fmt(x.averagePercent, '%')}
                      </td>
                      <td className="num" data-label={t('analytics.fullScoreRate')}>
                        {fmt(x.fullScoreRate, '%')}
                      </td>
                      <td className="num" data-label={t('stats.submitted')}>
                        {x.submittedStudents} / {x.assignedStudents}
                      </td>
                      <td className="num" data-label={t('analytics.avgAttempts')}>
                        {fmt(x.averageAttempts)}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <p className="muted small mt">{t('analytics.difficultyHint')}</p>
          </section>

          <div className="grid-cards">
            <section className="card">
              <h2>{t('analytics.hardestTests')}</h2>
              {a.hardestTests.length === 0 ? (
                <p className="muted">{t('stats.noData')}</p>
              ) : (
                <BarList
                  items={a.hardestTests.map((x) => ({
                    label: `${x.assignmentTitle} · ${t('analytics.test')} ${x.orderIndex}${x.isHidden ? ' 🔒' : ''}`,
                    value: x.passRate,
                    tone: toneFor(x.passRate),
                  }))}
                  max={100}
                  format={(v) => `${v}%`}
                />
              )}
            </section>
            <section className="card">
              <h2>{t('analytics.groups')}</h2>
              {a.groups.length === 0 ? (
                <p className="muted">{t('stats.noData')}</p>
              ) : (
                <div className="table-wrap">
                  <table className="table">
                    <thead>
                      <tr>
                        <th>{t('analytics.group')}</th>
                        <th className="num">{t('analytics.average')}</th>
                        <th className="num">{t('analytics.completion')}</th>
                        <th className="num">{t('analytics.fullScores')}</th>
                      </tr>
                    </thead>
                    <tbody>
                      {a.groups.map((g) => (
                        <tr key={g.groupId}>
                          <td data-label={t('analytics.group')}>
                            <Link to={`/teacher/statistics?group=${g.groupId}`}>{g.groupName}</Link>
                            <div className="muted small">
                              {g.students} {t('analytics.students').toLowerCase()} · {g.assignments} {t('analytics.assignments').toLowerCase()}
                            </div>
                          </td>
                          <td className="num" data-label={t('analytics.average')}>
                            {fmt(g.averagePercent, '%')}
                          </td>
                          <td className="num" data-label={t('analytics.completion')}>
                            {fmt(g.completionRate, '%')}
                          </td>
                          <td className="num" data-label={t('analytics.fullScores')}>
                            {g.fullScores}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </section>
          </div>
        </>
      )}
    </>
  )
}
