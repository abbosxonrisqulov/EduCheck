import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useSearchParams } from 'react-router'
import { Alert, Badge, EmptyState, Modal, PageHeader, Spinner } from '../../components/ui'
import { useAsync } from '../../hooks/useAsync'
import { similarityService } from '../../services/featuresService'
import { assignmentsService } from '../../services/teachingService'
import type { LineRange, SimilarityPair, SimilarityStudent } from '../../types/api'
import { formatDateTime } from '../../utils/format'
import { fmt } from '../statistics/format'
import { StatCards } from '../statistics/StatCards'

const thresholds = [40, 50, 60, 70, 80, 90]

/**
 * O'qituvchi: talabalar yechimlaridagi o'xshash kod qismlari. Natija ayblov emas, faqat tekshirish uchun signal.
 */
export function SimilarityPage() {
  const { t } = useTranslation()
  const [params, setParams] = useSearchParams()
  const assignmentId = params.get('assignment') ?? ''
  const threshold = Number(params.get('min') ?? 60)
  const [comparing, setComparing] = useState<SimilarityPair | null>(null)
  const assignments = useAsync(() => assignmentsService.list(), [])
  const report = useAsync(
    () => (assignmentId ? similarityService.report(assignmentId, threshold) : Promise.resolve(null)),
    [assignmentId, threshold],
  )
  const r = report.data
  const options = assignments.data?.filter((a) => a.status !== 'Draft') ?? []

  const select = (key: string, value: string) => {
    const next = new URLSearchParams(params)
    if (value) next.set(key, value)
    else next.delete(key)
    setParams(next, { replace: true })
  }

  return (
    <>
      <PageHeader title={t('similarity.title')} subtitle={t('similarity.subtitle')} />
      <Alert kind="info">{t('similarity.disclaimer')}</Alert>
      <div className="toolbar">
        <select value={assignmentId} onChange={(e) => select('assignment', e.target.value)} aria-label={t('similarity.selectAssignment')}>
          <option value="">{t('similarity.selectAssignment')}</option>
          {options.map((a) => (
            <option key={a.id} value={a.id}>
              {a.subjectName}: {a.title}
            </option>
          ))}
        </select>
        <label className="toolbar__label">
          {t('similarity.threshold')}{' '}
          <select value={threshold} onChange={(e) => select('min', e.target.value)}>
            {thresholds.map((v) => (
              <option key={v} value={v}>
                ≥ {v}%
              </option>
            ))}
          </select>
        </label>
      </div>
      <Alert>{report.error}</Alert>
      {!assignmentId ? null : report.loading && !r ? (
        <Spinner />
      ) : !r ? null : (
        <>
          <StatCards
            items={[
              { label: t('similarity.compared'), value: r.comparedSubmissions },
              { label: t('similarity.skipped'), value: r.skippedShort },
              { label: t('similarity.pairs'), value: r.pairs.length },
            ]}
          />
          <section className="card">
            {r.pairs.length === 0 ? (
              <EmptyState title={t('similarity.noPairs')} />
            ) : (
              <div className="table-wrap">
                <table className="table">
                  <thead>
                    <tr>
                      <th>{t('similarity.first')}</th>
                      <th>{t('similarity.second')}</th>
                      <th className="num">{t('similarity.score')}</th>
                      <th>{t('similarity.level')}</th>
                      <th className="table__actions" />
                    </tr>
                  </thead>
                  <tbody>
                    {r.pairs.map((p) => (
                      <tr key={`${p.first.submissionId}-${p.second.submissionId}`}>
                        <td data-label={t('similarity.first')}>
                          <StudentCell s={p.first} />
                        </td>
                        <td data-label={t('similarity.second')}>
                          <StudentCell s={p.second} />
                        </td>
                        <td className="num" data-label={t('similarity.score')}>
                          <strong>{fmt(p.similarity, '%')}</strong>
                          <div className="muted small">
                            {p.matchedFragments} {t('similarity.fragments').toLowerCase()}
                          </div>
                        </td>
                        <td data-label={t('similarity.level')}>
                          <Badge tone={p.level === 'High' ? 'red' : 'amber'}>
                            {p.level === 'High' ? t('similarity.levelHigh') : t('similarity.levelMedium')}
                          </Badge>
                        </td>
                        <td className="table__actions">
                          <button type="button" className="btn btn--ghost btn--sm" onClick={() => setComparing(p)}>
                            {t('similarity.compare')}
                          </button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
            <p className="muted small mt">{t('similarity.howItWorks')}</p>
          </section>
        </>
      )}
      <Modal title={t('similarity.compareTitle')} open={comparing !== null} onClose={() => setComparing(null)} wide>
        {comparing && <Comparison assignmentId={assignmentId} pair={comparing} />}
      </Modal>
    </>
  )
}

function StudentCell({ s }: { s: SimilarityStudent }) {
  const { t } = useTranslation()
  return (
    <>
      <Link to={`/submissions/${s.submissionId}`}>{s.fullName}</Link>
      <div className="muted small">
        {t('similarity.attempt', { n: s.attemptNumber })} · {formatDateTime(s.submittedAtUtc)}
      </div>
    </>
  )
}

function Comparison({ assignmentId, pair }: { assignmentId: string; pair: SimilarityPair }) {
  const { t } = useTranslation()
  const data = useAsync(
    () => similarityService.compare(assignmentId, pair.first.submissionId, pair.second.submissionId),
    [assignmentId, pair.first.submissionId, pair.second.submissionId],
  )
  const c = data.data
  if (data.error) return <Alert>{data.error}</Alert>
  if (!c) return <Spinner />
  return (
    <>
      <p className="muted small">
        {t('similarity.score')}: <strong>{fmt(c.similarity, '%')}</strong> · {t('similarity.matchedHint')}
      </p>
      <div className="code-compare">
        <CodeView title={c.first.fullName} source={c.firstSource} lines={c.firstLines} />
        <CodeView title={c.second.fullName} source={c.secondSource} lines={c.secondLines} />
      </div>
    </>
  )
}

function CodeView({ title, source, lines }: { title: string; source: string; lines: LineRange[] }) {
  const marked = (n: number) => lines.some((r) => n >= r.start && n <= r.end)
  return (
    <div className="code-compare__pane">
      <h3>{title}</h3>
      <pre className="code-view">
        {source.split('\n').map((line, i) => (
          <div key={i} className={`code-view__line${marked(i + 1) ? ' code-view__line--match' : ''}`}>
            <span className="code-view__no">{i + 1}</span>
            <code>{line || ' '}</code>
          </div>
        ))}
      </pre>
    </div>
  )
}
