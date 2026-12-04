import { useState, type FormEvent } from 'react'
import { Alert } from '../components/ui'
import { getErrorMessage } from '../services/apiClient'
import { submissionsService } from '../services/studentService'
import type { SubmissionDetails } from '../types/api'

/** O'qituvchi: bahoni qo'lda o'zgartirish (izoh bilan) va qayta tekshirish. */
export function TeacherGradePanel({ submission, onChanged }: { submission: SubmissionDetails; onChanged: (s: SubmissionDetails) => void }) {
  const grade = submission.grade
  const [score, setScore] = useState(grade?.overrideScore?.toString() ?? '')
  const [comment, setComment] = useState(grade?.teacherComment ?? '')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const checking = submission.status === 'Pending' || submission.status === 'Running'

  const save = async (e: FormEvent) => {
    e.preventDefault()
    if (!grade) return
    const value = score.trim() === '' ? null : Number(score)
    if (value !== null && (!Number.isFinite(value) || value < 0 || value > grade.maxScore)) {
      setError(`Ball 0 dan ${grade.maxScore} gacha bo‘lishi kerak (bo‘sh = avtomatik ball).`)
      return
    }
    setBusy(true)
    setError(null)
    setNotice(null)
    try {
      onChanged(await submissionsService.overrideGrade(submission.id, value, comment.trim() || null))
      setNotice('Baho saqlandi. Talaba uni ko‘radi.')
    } catch (err) {
      setError(getErrorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  const regrade = async () => {
    setBusy(true)
    setError(null)
    setNotice(null)
    try {
      onChanged(await submissionsService.regrade(submission.id))
      setNotice('Qayta tekshirish navbatga qo‘yildi.')
    } catch (err) {
      setError(getErrorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  return (
    <section className="card">
      <div className="section-head">
        <h2>O‘qituvchi bahosi</h2>
        <button type="button" className="btn btn--ghost btn--sm" onClick={regrade} disabled={busy || checking}>
          Qayta tekshirish
        </button>
      </div>
      <Alert>{error}</Alert>
      <Alert kind="success">{notice}</Alert>
      {grade ? (
        <form className="grade-form" onSubmit={save}>
          <div className="field">
            <label htmlFor="override">Ball (avtomatik: {grade.autoScore})</label>
            <input id="override" type="number" min={0} max={grade.maxScore} step={0.5} value={score} placeholder="avtomatik" onChange={(e) => setScore(e.target.value)} />
          </div>
          <div className="field">
            <label htmlFor="comment">Izoh talabaga</label>
            <input id="comment" maxLength={2000} value={comment} onChange={(e) => setComment(e.target.value)} />
          </div>
          <div className="field">
            <button type="submit" className="btn btn--primary" disabled={busy}>
              Saqlash
            </button>
          </div>
        </form>
      ) : (
        <p className="muted">Avtomatik tekshiruv tugagach, bahoni shu yerda o‘zgartirishingiz mumkin.</p>
      )}
    </section>
  )
}
