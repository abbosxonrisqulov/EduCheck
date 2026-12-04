import { useTranslation } from 'react-i18next'
import { Alert, EmptyState, PageHeader, Spinner } from '../../components/ui'
import { useAsync } from '../../hooks/useAsync'
import { statisticsService } from '../../services/statisticsService'
import { BarList } from './charts'
import { fmt, toneFor } from './format'
import { StatCards } from './StatCards'

/** Talaba: o'z natijalari va guruhdagi o'rni (boshqa talabalar ko'rsatilmaydi). */
export function StudentResultsPage() {
  const { t } = useTranslation()
  const stats = useAsync(() => statisticsService.me(), [])
  const s = stats.data

  return (
    <>
      <PageHeader title={t('stats.studentTitle')} subtitle={t('stats.studentSubtitle')} />
      <Alert>{stats.error}</Alert>
      {stats.loading && !s ? (
        <Spinner />
      ) : !s ? null : s.assignments === 0 ? (
        <EmptyState title={t('myAssignments.emptyAll')} />
      ) : (
        <>
          <StatCards
            items={[
              { label: t('stats.completed'), value: `${s.completed} / ${s.assignments}` },
              { label: t('stats.earned'), value: `${fmt(s.earnedScore)} / ${fmt(s.maxScore)}` },
              { label: t('stats.percent'), value: fmt(s.percent, '%') },
              { label: t('stats.submissions'), value: s.totalSubmissions },
            ]}
          />
          <div className="grid-cards">
            <section className="card">
              <h2>{t('stats.bySubject')}</h2>
              <BarList
                items={s.subjects.map((x) => ({ label: x.subjectName, value: x.percent, tone: toneFor(x.percent) }))}
                max={100}
                format={(v) => `${v}%`}
              />
            </section>
            <section className="card">
              <h2>{t('stats.ranks')}</h2>
              {s.ranks.length === 0 ? (
                <p className="muted">{t('stats.noRanks')}</p>
              ) : (
                <ul className="deadline-list">
                  {s.ranks.map((r) => (
                    <li key={r.groupId}>
                      <strong>{r.groupName}</strong>
                      <span className="muted">{t('stats.rank', { rank: r.rank, of: r.of })}</span>
                    </li>
                  ))}
                </ul>
              )}
            </section>
          </div>
        </>
      )}
    </>
  )
}
