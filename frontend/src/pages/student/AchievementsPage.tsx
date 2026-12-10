import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { Alert, PageHeader, Spinner } from '../../components/ui'
import { useAsync } from '../../hooks/useAsync'
import { gamificationService } from '../../services/featuresService'
import type { BadgeCode } from '../../types/api'
import { formatDateTime } from '../../utils/format'
import { fmt } from '../statistics/format'
import { StatCards } from '../statistics/StatCards'

const badgeIcons: Record<BadgeCode, string> = {
  first_steps: '🚀',
  first_full_score: '⭐',
  persistent: '💪',
  perfectionist: '🎯',
  first_try: '⚡',
  punctual: '⏰',
  hard_nut: '🏔️',
  never_give_up: '🔥',
  active_days: '📅',
  marathoner: '🏅',
}

/** Darajalar nomi 7-darajagacha; undan yuqorisi "Ekspert". */
const levelKey = (level: number) => `gamification.levels.${Math.min(Math.max(level, 1), 7)}`

/** Talaba: XP, daraja, nishonlar va oxirgi bajarilgan topshiriqlar. */
export function AchievementsPage() {
  const { t } = useTranslation()
  const state = useAsync(() => gamificationService.me(), [])
  const g = state.data

  if (state.error) return <Alert>{state.error}</Alert>
  if (!g) return <Spinner />

  const span = Math.max(1, g.nextLevelXp - g.levelStartXp)
  const progress = Math.min(100, ((g.xp - g.levelStartXp) / span) * 100)

  return (
    <>
      <PageHeader title={t('gamification.title')} subtitle={t('gamification.subtitle')} />

      <section className="card level-card">
        <div className="level-card__badge" aria-hidden>
          {g.level}
        </div>
        <div>
          <p className="level-card__title">
            {t('gamification.level', { level: g.level })} · {t(levelKey(g.level))}
          </p>
          <span className="bar" role="progressbar" aria-valuemin={g.levelStartXp} aria-valuemax={g.nextLevelXp} aria-valuenow={g.xp}>
            <span className="bar__fill" style={{ width: `${progress}%` }} />
          </span>
          <span className="muted small">
            {g.xp} {t('gamification.xp')} · {t('gamification.toNext', { xp: g.nextLevelXp - g.xp })}
          </span>
        </div>
      </section>

      <StatCards
        items={[
          { label: t('gamification.totalXp'), value: g.xp },
          { label: t('gamification.completed'), value: `${g.completedAssignments} / ${g.totalAssignments}` },
          { label: t('gamification.fullScores'), value: g.fullScores },
          { label: t('gamification.streak'), value: `${g.currentStreakDays} 🔥` },
        ]}
      />

      <section className="card">
        <h2>
          {t('gamification.badges')}{' '}
          <span className="muted small">
            {g.badges.filter((b) => b.earned).length} / {g.badges.length}
          </span>
        </h2>
        <div className="badges">
          {g.badges.map((b) => (
            <div key={b.code} className={`badge-tile ${b.earned ? 'badge-tile--earned' : 'badge-tile--locked'}`}>
              <div className="badge-tile__icon" aria-hidden>
                {badgeIcons[b.code] ?? '🏆'}
              </div>
              <p className="badge-tile__title">{t(`gamification.badge.${b.code}.title`)}</p>
              <p className="muted small">{t(`gamification.badge.${b.code}.desc`, { n: b.target })}</p>
              {b.earned ? (
                <p className="small">{t('gamification.earnedAt', { date: formatDateTime(b.earnedAtUtc) })}</p>
              ) : (
                <>
                  <span className="bar" aria-hidden>
                    <span className="bar__fill" style={{ width: `${(b.progress / b.target) * 100}%` }} />
                  </span>
                  <p className="muted small">{t('gamification.progress', { progress: b.progress, target: b.target })}</p>
                </>
              )}
            </div>
          ))}
        </div>
      </section>

      <section className="card">
        <h2>{t('gamification.recent')}</h2>
        {g.recent.length === 0 ? (
          <p className="muted">
            {t('gamification.noRecent')} <Link to="/student/assignments">{t('nav.myAssignments')} →</Link>
          </p>
        ) : (
          <div className="table-wrap">
            <table className="table">
              <tbody>
                {g.recent.map((r) => (
                  <tr key={r.assignmentId}>
                    <td>
                      <Link to={`/student/assignments/${r.assignmentId}`}>{r.title}</Link>
                      <div className="muted small">{r.subjectName}</div>
                    </td>
                    <td className="num">
                      {fmt(r.score)} / {fmt(r.maxScore)} <span className="muted small">({fmt(r.percent, '%')})</span>
                    </td>
                    <td className="num">
                      <strong>+{r.xp}</strong> {t('gamification.xp')}
                    </td>
                    <td className="muted small">{formatDateTime(r.completedAtUtc)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
        <p className="muted small mt">{t('gamification.howXp')}</p>
      </section>
    </>
  )
}
