import { useCallback, useState } from 'react'
import { Alert, Badge } from '../components/ui'
import { useAsync } from '../hooks/useAsync'
import { usePolling } from '../hooks/usePolling'
import { getErrorMessage } from '../services/apiClient'
import { submissionsService } from '../services/studentService'
import type { AiFeedbackStatus, SubmissionStatus, UiLanguage } from '../types/api'
import { formatDateTime } from '../utils/format'

const statusLabels: Record<AiFeedbackStatus, string> = {
  Pending: 'Navbatda',
  Running: 'Tayyorlanmoqda',
  Ready: 'Tayyor',
  Failed: 'Xato',
}
const statusTone = { Pending: 'blue', Running: 'blue', Ready: 'green', Failed: 'red' } as const

const languages: { value: UiLanguage; label: string }[] = [
  { value: 'uz', label: 'O‘zbekcha' },
  { value: 'ru', label: 'Русский' },
  { value: 'en', label: 'English' },
]

/**
 * AI tushuntirishlari. Yordamchi faqat talabaning kodi va ochiq testlar natijasini ko'radi,
 * yashirin testlar ma'lumoti unga berilmaydi. Tushuntirish bahoga ta'sir qilmaydi.
 */
export function AiFeedbackPanel({ submissionId, submissionStatus }: { submissionId: string; submissionStatus: SubmissionStatus }) {
  const feedback = useAsync(() => submissionsService.listAiFeedback(submissionId), [submissionId, submissionStatus])
  const data = feedback.data
  const [language, setLanguage] = useState<UiLanguage>('uz')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const waiting = data?.items.some((f) => f.status === 'Pending' || f.status === 'Running') ?? false
  const reload = useCallback(() => feedback.reload(), [feedback])
  usePolling(reload, waiting, 3000)

  if (!data) return feedback.error ? <Alert>{feedback.error}</Alert> : null
  if (!data.enabled && data.items.length === 0) return null

  const request = async () => {
    setBusy(true)
    setError(null)
    try {
      await submissionsService.requestAiFeedback(submissionId, language)
      feedback.reload()
    } catch (err) {
      setError(getErrorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  return (
    <section className="card ai-panel">
      <div className="card__header">
        <h2>AI yordamchi</h2>
        {data.enabled && <span className="muted small">Bugun yana {data.remainingToday} ta so‘rov mumkin</span>}
      </div>
      <p className="muted small">
        AI xatoni tushuntiradi va maslahat beradi, lekin tayyor yechim yozmaydi va baho qo‘ymaydi. Yashirin testlar
        ma’lumoti AI’ga yuborilmaydi.
      </p>

      {data.enabled && (
        <div className="ai-panel__actions">
          <select value={language} onChange={(e) => setLanguage(e.target.value as UiLanguage)} aria-label="Javob tili">
            {languages.map((l) => (
              <option key={l.value} value={l.value}>
                {l.label}
              </option>
            ))}
          </select>
          <button className="btn btn--primary" onClick={request} disabled={busy || !data.canRequest}>
            {busy ? 'Yuborilmoqda…' : 'Tushuntirish so‘rash'}
          </button>
          {!data.canRequest && data.cannotRequestReason && <span className="muted small">{data.cannotRequestReason}</span>}
        </div>
      )}
      {error && <Alert>{error}</Alert>}

      {data.items.map((f) => (
        <article key={f.id} className="ai-feedback">
          <header className="ai-feedback__meta">
            <Badge tone={statusTone[f.status]}>{statusLabels[f.status]}</Badge>
            <span className="muted small">
              {formatDateTime(f.createdAtUtc)} · {f.model} · {f.language}
            </span>
          </header>
          {(f.status === 'Pending' || f.status === 'Running') && <p className="muted">Tushuntirish tayyorlanmoqda…</p>}
          {f.status === 'Failed' && <p className="muted">{f.errorMessage}</p>}
          {f.explanation && <p className="ai-feedback__text">{f.explanation}</p>}
          {f.suggestions.length > 0 && (
            <ul className="ai-feedback__list">
              {f.suggestions.map((s, i) => (
                <li key={i}>{s}</li>
              ))}
            </ul>
          )}
        </article>
      ))}
    </section>
  )
}
