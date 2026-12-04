import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Alert, Badge } from '../../components/ui'
import { getErrorMessage } from '../../services/apiClient'
import { studentService } from '../../services/studentService'
import type { RunResult } from '../../types/api'
import { testResultLabels } from '../../types/labels'

/**
 * "Sinab ko'rish": kod namunaviy testlarda yoki talabaning o'z kirishi bilan Judge0'da bajariladi.
 * Natija urinish sifatida saqlanmaydi va bahoga ta'sir qilmaydi.
 */
export function RunPanel({ assignmentId, code, disabled }: { assignmentId: string; code: string; disabled: boolean }) {
  const { t } = useTranslation()
  const [useCustom, setUseCustom] = useState(false)
  const [customInput, setCustomInput] = useState('')
  const [results, setResults] = useState<RunResult[] | null>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const run = async () => {
    setBusy(true)
    setError(null)
    try {
      setResults(await studentService.run(assignmentId, code, useCustom ? customInput : null))
    } catch (e) {
      setResults(null)
      setError(getErrorMessage(e))
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="run-panel">
      <div className="toolbar">
        <button type="button" className="btn btn--ghost" onClick={run} disabled={busy || disabled || !code.trim()}>
          {busy ? t('run.running') : t('run.run')}
        </button>
        <label className="checkbox">
          <input type="checkbox" checked={useCustom} onChange={(e) => setUseCustom(e.target.checked)} /> {t('run.custom')}
        </label>
        <span className="muted small">{t('run.notCounted')}</span>
      </div>
      {useCustom && (
        <textarea
          className="mono"
          rows={3}
          placeholder={t('run.stdin')}
          value={customInput}
          onChange={(e) => setCustomInput(e.target.value)}
          aria-label={t('run.custom')}
        />
      )}
      <Alert>{error}</Alert>
      {results?.map((r, i) => (
        <div key={i} className="run-result">
          <div className="run-result__head">
            <strong>{r.orderIndex != null ? t('run.sample', { n: r.orderIndex }) : t('run.yourInput')}</strong>
            {r.status && <Badge tone={r.status === 'Passed' ? 'green' : 'red'}>{testResultLabels[r.status]}</Badge>}
            {r.timeMs != null && <span className="muted small">{r.timeMs} ms</span>}
          </div>
          <div className="sample">
            <div>
              <span className="muted small">{t('run.output')}</span>
              <pre className="io io--block">{r.stdout ?? ' '}</pre>
            </div>
            {r.expectedOutput != null && (
              <div>
                <span className="muted small">{t('run.expected')}</span>
                <pre className="io io--block">{r.expectedOutput}</pre>
              </div>
            )}
          </div>
          {r.stderr && <pre className="io io--block io--error">{r.stderr}</pre>}
        </div>
      ))}
    </div>
  )
}
