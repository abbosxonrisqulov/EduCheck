import type { DailyCount } from '../../types/api'

/** Gorizontal ustunli ro'yxat (kutubxonasiz, sof CSS). */
export function BarList({ items, max, format = (v) => String(v) }: {
  items: { label: string; value: number; tone?: 'good' | 'warn' | 'bad' }[]
  max: number
  format?: (value: number) => string
}) {
  return (
    <ul className="bar-list">
      {items.map((item) => (
        <li key={item.label}>
          <span>{item.label}</span>
          <span className="bar" aria-hidden>
            <span
              className={`bar__fill${item.tone ? ` bar__fill--${item.tone}` : ''}`}
              style={{ width: `${max > 0 ? Math.min(100, (item.value / max) * 100) : 0}%` }}
            />
          </span>
          <span className="bar-list__value">{format(item.value)}</span>
        </li>
      ))}
    </ul>
  )
}


/** Kunlik urinishlar uchun kichik ustunli diagramma. */
export function DailyChart({ days }: { days: DailyCount[] }) {
  const max = Math.max(1, ...days.map((d) => d.count))
  const label = (iso: string) => iso.slice(8, 10) + '.' + iso.slice(5, 7)
  return (
    <>
      <div className="spark" role="img" aria-label={days.map((d) => `${label(d.date)}: ${d.count}`).join(', ')}>
        {days.map((d) => (
          <span key={d.date} className="spark__bar" style={{ height: `${(d.count / max) * 100}%` }} title={`${label(d.date)}: ${d.count}`} />
        ))}
      </div>
      {days.length > 0 && (
        <div className="spark-labels">
          <span>{label(days[0].date)}</span>
          <span>{label(days[days.length - 1].date)}</span>
        </div>
      )}
    </>
  )
}
