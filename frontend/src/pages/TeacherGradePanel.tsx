import { useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Alert } from '../components/ui'
import { getErrorMessage } from '../services/apiClient'
import { submissionsService } from '../services/studentService'
import type { SubmissionDetails } from '../types/api'

/** O'qituvchi: bahoni qo'lda o'zgartirish (izoh bilan) va qayta tekshirish. */
export function TeacherGradePanel({ submission, onChanged }: { submission: SubmissionDetails; onChanged: (s: SubmissionDetails) => void }) {
  const { t } = useTranslation()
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
      setError(t('grade.rangeError', { max: grade.maxScore }))
      return
    }
    setBusy(true)
    setError(null)
    setNotice(null)
    try {
      onChanged(await submissionsService.overrideGrade(submission.id, value, comment.trim() || null))
      setNotice(t('grade.saved'))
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
      setNotice(t('grade.regradeQueued'))
    } catch (err) {
      setError(getErrorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  return (
    <section className="card">
      <div className="section-head">
        <h2>{t('grade.title')}</h2>
        <button type="button" className="btn btn--ghost btn--sm" onClick={regrade} disabled={busy || checking}>
          {t('grade.regrade')}
        </button>
      </div>
      <Alert>{error}</Alert>
      <Alert kind="success">{notice}</Alert>
      {grade ? (
        <form className="grade-form" onSubmit={save}>
          <div className="field">
            <label htmlFor="override">{t('grade.score', { auto: grade.autoScore })}</label>
            <input id="override" type="number" min={0} max={grade.maxScore} step={0.5} value={score} placeholder={t('grade.auto')} onChange={(e) => setScore(e.target.value)} />
          </div>
          <div className="field">
            <label htmlFor="comment">{t('grade.comment')}</label>
            <input id="comment" maxLength={2000} value={comment} onChange={(e) => setComment(e.target.value)} />
          </div>
          <div className="field">
            <button type="submit" className="btn btn--primary" disabled={busy}>
              {t('common.save')}
            </button>
          </div>
        </form>
      ) : (
        <p className="muted">{t('grade.notGraded')}</p>
      )}
    </section>
  )
}
