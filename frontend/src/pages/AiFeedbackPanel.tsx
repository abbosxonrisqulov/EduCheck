import { useCallback, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Alert, Badge } from '../components/ui'
import { useAsync } from '../hooks/useAsync'
import { usePolling } from '../hooks/usePolling'
import { getErrorMessage } from '../services/apiClient'
import { submissionsService } from '../services/studentService'
import { languages } from '../i18n'
import type { SubmissionStatus, UiLanguage } from '../types/api'
import { aiStatusLabels } from '../types/labels'
import { formatDateTime } from '../utils/format'

const statusTone = { Pending: 'blue', Running: 'blue', Ready: 'green', Failed: 'red' } as const


/**
 * AI tushuntirishlari. Yordamchi faqat talabaning kodi va ochiq testlar natijasini ko'radi,
 * yashirin testlar ma'lumoti unga berilmaydi. Tushuntirish bahoga ta'sir qilmaydi.
 */
export function AiFeedbackPanel({ submissionId, submissionStatus }: { submissionId: string; submissionStatus: SubmissionStatus }) {
  const { t, i18n } = useTranslation()
  const feedback = useAsync(() => submissionsService.listAiFeedback(submissionId), [submissionId, submissionStatus])
  const data = feedback.data
  const [language, setLanguage] = useState<UiLanguage>(i18n.language as UiLanguage)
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
        <h2>{t('ai.title')}</h2>
        {data.enabled && <span className="muted small">{t('ai.remaining', { count: data.remainingToday })}</span>}
      </div>
      <p className="muted small">
        {t('ai.disclaimer')}
      </p>

      {data.enabled && (
        <div className="ai-panel__actions">
          <select value={language} onChange={(e) => setLanguage(e.target.value as UiLanguage)} aria-label={t('ai.responseLanguage')}>
            {languages.map((l) => (
              <option key={l.code} value={l.code}>
                {l.label}
              </option>
            ))}
          </select>
          <button className="btn btn--primary" onClick={request} disabled={busy || !data.canRequest}>
            {busy ? t('common.submitting') : t('ai.request')}
          </button>
          {!data.canRequest && data.cannotRequestReason && <span className="muted small">{data.cannotRequestReason}</span>}
        </div>
      )}
      {error && <Alert>{error}</Alert>}

      {data.items.map((f) => (
        <article key={f.id} className="ai-feedback">
          <header className="ai-feedback__meta">
            <Badge tone={statusTone[f.status]}>{aiStatusLabels[f.status]}</Badge>
            <span className="muted small">
              {formatDateTime(f.createdAtUtc)} · {f.model} · {f.language}
            </span>
          </header>
          {(f.status === 'Pending' || f.status === 'Running') && <p className="muted">{t('ai.preparing')}</p>}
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
