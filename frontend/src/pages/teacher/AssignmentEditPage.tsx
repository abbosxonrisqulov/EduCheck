import { useState, type FormEvent } from 'react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router'
import { Alert, Badge, ConfirmDialog, Field, PageHeader, Spinner } from '../../components/ui'
import { useAsync } from '../../hooks/useAsync'
import { getErrorMessage } from '../../services/apiClient'
import { assignmentsService, groupsService, subjectsService } from '../../services/teachingService'
import type { Assignment, AssignmentDifficulty, ProgrammingLanguage, SaveAssignment } from '../../types/api'
import { difficultyLabels, languageLabels, statusLabels, statusTone } from '../../types/labels'
import { formatDateTime, fromLocalInput, toLocalInput } from '../../utils/format'
import { hasErrors, maxLength, numberRange, required, validate, type Errors } from '../../utils/validation'
import { AssignmentSubmissions } from './AssignmentSubmissions'
import { TestCasesSection } from './TestCasesSection'

type Form = {
  subjectId: string
  title: string
  description: string
  topic: string
  language: ProgrammingLanguage
  difficulty: AssignmentDifficulty
  dueAt: string
  maxScore: string
  maxAttempts: string
  timeLimitMs: string
  memoryLimitMb: string
  groupIds: string[]
}

function defaultDue() {
  const d = new Date()
  d.setDate(d.getDate() + 7)
  d.setHours(23, 59, 0, 0)
  return toLocalInput(d.toISOString())
}

const toForm = (a: Assignment): Form => ({
  subjectId: a.subjectId,
  title: a.title,
  description: a.description,
  topic: a.topic ?? '',
  language: a.language,
  difficulty: a.difficulty,
  dueAt: toLocalInput(a.dueAtUtc),
  maxScore: String(a.maxScore),
  maxAttempts: String(a.maxAttempts),
  timeLimitMs: String(a.timeLimitMs),
  memoryLimitMb: String(Math.round(a.memoryLimitKb / 1024)),
  groupIds: a.groups.map((g) => g.groupId),
})

export function AssignmentEditPage() {
  const { id } = useParams()
  const isNew = !id
  const loaded = useAsync(() => (id ? assignmentsService.get(id) : Promise.resolve(null)), [id])

  if (loaded.loading) return <Spinner />
  if (loaded.error) return <Alert>{loaded.error}</Alert>
  // key: boshqa topshiriqqa o'tilganda forma qayta yaratiladi.
  return <AssignmentEditor key={id ?? 'new'} initial={isNew ? null : loaded.data!} />
}

function AssignmentEditor({ initial }: { initial: Assignment | null }) {
  const navigate = useNavigate()
  const [params] = useSearchParams()
  const [assignment, setAssignment] = useState<Assignment | null>(initial)
  const subjects = useAsync(() => subjectsService.list(), [])
  const groups = useAsync(() => groupsService.list(), [])

  const [form, setForm] = useState<Form>(() =>
    initial
      ? toForm(initial)
      : {
          subjectId: params.get('subjectId') ?? '',
          title: '',
          description: '',
          topic: '',
          language: 'Python',
          difficulty: 'Medium',
          dueAt: defaultDue(),
          maxScore: '100',
          maxAttempts: '0',
          timeLimitMs: '2000',
          memoryLimitMb: '128',
          groupIds: [],
        },
  )
  const [errors, setErrors] = useState<Errors<Form>>({})
  const [serverError, setServerError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const [confirmDelete, setConfirmDelete] = useState(false)

  const set = <K extends keyof Form>(key: K, value: Form[K]) => setForm((f) => ({ ...f, [key]: value }))

  const save = async (e: FormEvent) => {
    e.preventDefault()
    const v = validate(form, {
      subjectId: [required],
      title: [required, maxLength(200)],
      description: [required, maxLength(20000)],
      topic: [maxLength(100)],
      dueAt: [required],
      maxScore: [numberRange(1, 1000)],
      maxAttempts: [numberRange(0, 100)],
      timeLimitMs: [numberRange(100, 10000)],
      memoryLimitMb: [numberRange(16, 512)],
    })
    if (!v.dueAt && new Date(form.dueAt) <= new Date() && form.dueAt !== (initial && toLocalInput(initial.dueAtUtc))) {
      v.dueAt = 'Muddat kelajakda bo‘lishi kerak'
    }
    setErrors(v)
    if (hasErrors(v)) return

    const payload: SaveAssignment = {
      subjectId: form.subjectId,
      title: form.title.trim(),
      description: form.description.trim(),
      language: form.language,
      difficulty: form.difficulty,
      dueAtUtc:
        initial && form.dueAt === toLocalInput(initial.dueAtUtc) ? initial.dueAtUtc : fromLocalInput(form.dueAt),
      maxScore: Number(form.maxScore),
      maxAttempts: Number(form.maxAttempts),
      timeLimitMs: Number(form.timeLimitMs),
      memoryLimitKb: Number(form.memoryLimitMb) * 1024,
      groupIds: form.groupIds,
      topic: form.topic.trim() || null,
    }

    setBusy(true)
    setServerError(null)
    setNotice(null)
    try {
      if (assignment) {
        const updated = await assignmentsService.update(assignment.id, payload)
        setAssignment(updated)
        setNotice('Saqlandi.')
      } else {
        const created = await assignmentsService.create(payload)
        navigate(`/teacher/assignments/${created.id}`, { replace: true })
      }
    } catch (err) {
      setServerError(getErrorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  const runAction = async (action: 'publish' | 'close' | 'reopen', message: string) => {
    if (!assignment) return
    setBusy(true)
    setServerError(null)
    setNotice(null)
    try {
      setAssignment(await assignmentsService[action](assignment.id))
      setNotice(message)
    } catch (err) {
      setServerError(getErrorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  const remove = async () => {
    if (!assignment) return
    setBusy(true)
    try {
      await assignmentsService.remove(assignment.id)
      navigate('/teacher/assignments', { replace: true })
    } catch (err) {
      setServerError(getErrorMessage(err))
      setConfirmDelete(false)
      setBusy(false)
    }
  }

  const refreshCounts = async () => {
    if (assignment) setAssignment(await assignmentsService.get(assignment.id))
  }

  return (
    <>
      <p className="breadcrumbs">
        <Link to="/teacher/assignments">← Topshiriqlar</Link>
      </p>
      <PageHeader
        title={assignment ? assignment.title : 'Yangi topshiriq'}
        subtitle={
          assignment && (
            <>
              <Badge tone={statusTone[assignment.status]}>{statusLabels[assignment.status]}</Badge>
              {assignment.publishedAtUtc && <> · e’lon qilingan: {formatDateTime(assignment.publishedAtUtc)}</>}
            </>
          )
        }
        actions={
          assignment && (
            <>
              {assignment.status === 'Draft' && (
                <>
                  <button type="button" className="btn btn--ghost btn--danger-text" disabled={busy} onClick={() => setConfirmDelete(true)}>
                    O‘chirish
                  </button>
                  <button
                    type="button"
                    className="btn btn--primary"
                    disabled={busy}
                    onClick={() => runAction('publish', 'Topshiriq e’lon qilindi. Guruh talabalari uni ko‘ra oladi.')}
                  >
                    E’lon qilish
                  </button>
                </>
              )}
              {assignment.status === 'Published' && (
                <button type="button" className="btn btn--ghost" disabled={busy} onClick={() => runAction('close', 'Topshiriq yopildi.')}>
                  Yopish
                </button>
              )}
              {assignment.status === 'Closed' && (
                <button type="button" className="btn btn--ghost" disabled={busy} onClick={() => runAction('reopen', 'Topshiriq qayta ochildi.')}>
                  Qayta ochish
                </button>
              )}
            </>
          )
        }
      />

      <Alert>{serverError ?? subjects.error ?? groups.error}</Alert>
      <Alert kind="success">{notice}</Alert>
      {assignment?.status === 'Draft' && (
        <Alert kind="info">
          E’lon qilish uchun: kamida bitta ochiq (namunaviy) test, kamida bitta guruh va kelajakdagi muddat kerak.
        </Alert>
      )}

      <form className="card" onSubmit={save} noValidate>
        <h2>Asosiy ma’lumotlar</h2>
        <div className="grid-2">
          <Field label="Fan" error={errors.subjectId}>
            {(fid) => (
              <select
                id={fid}
                value={form.subjectId}
                onChange={(e) => set('subjectId', e.target.value)}
                disabled={assignment !== null && assignment.status !== 'Draft'}
              >
                <option value="">— tanlang —</option>
                {subjects.data?.map((s) => (
                  <option key={s.id} value={s.id}>
                    {s.code} · {s.name}
                  </option>
                ))}
              </select>
            )}
          </Field>
          <Field label="Nomi" error={errors.title}>
            {(fid) => <input id={fid} value={form.title} onChange={(e) => set('title', e.target.value)} placeholder="Ikki son yig‘indisi" />}
          </Field>
        </div>
        <Field label="Mavzu" error={errors.topic} hint="Masalan: Sikllar, Massivlar. Analitikada mavzular bo‘yicha natijalarni ko‘rish uchun">
          {(fid) => <input id={fid} value={form.topic} onChange={(e) => set('topic', e.target.value)} placeholder="Sikllar" />}
        </Field>
        <Field label="Shart (tavsif)" error={errors.description} hint="Masala sharti, kirish va chiqish formati, misollar">
          {(fid) => <textarea id={fid} rows={8} value={form.description} onChange={(e) => set('description', e.target.value)} />}
        </Field>
        <div className="grid-3">
          <Field label="Dasturlash tili">
            {(fid) => (
              <select id={fid} value={form.language} onChange={(e) => set('language', e.target.value as ProgrammingLanguage)}>
                {(Object.keys(languageLabels) as ProgrammingLanguage[]).map((l) => (
                  <option key={l} value={l}>
                    {languageLabels[l]}
                  </option>
                ))}
              </select>
            )}
          </Field>
          <Field label="Qiyinlik darajasi">
            {(fid) => (
              <select id={fid} value={form.difficulty} onChange={(e) => set('difficulty', e.target.value as AssignmentDifficulty)}>
                {(Object.keys(difficultyLabels) as AssignmentDifficulty[]).map((d) => (
                  <option key={d} value={d}>
                    {difficultyLabels[d]}
                  </option>
                ))}
              </select>
            )}
          </Field>
          <Field label="Topshirish muddati" error={errors.dueAt}>
            {(fid) => <input id={fid} type="datetime-local" value={form.dueAt} onChange={(e) => set('dueAt', e.target.value)} />}
          </Field>
        </div>
        <div className="grid-4">
          <Field label="Maksimal ball" error={errors.maxScore}>
            {(fid) => <input id={fid} type="number" min={1} value={form.maxScore} onChange={(e) => set('maxScore', e.target.value)} />}
          </Field>
          <Field label="Urinishlar soni" error={errors.maxAttempts} hint="0 = cheksiz">
            {(fid) => <input id={fid} type="number" min={0} value={form.maxAttempts} onChange={(e) => set('maxAttempts', e.target.value)} />}
          </Field>
          <Field label="Vaqt limiti (ms)" error={errors.timeLimitMs}>
            {(fid) => <input id={fid} type="number" min={100} step={100} value={form.timeLimitMs} onChange={(e) => set('timeLimitMs', e.target.value)} />}
          </Field>
          <Field label="Xotira limiti (MB)" error={errors.memoryLimitMb}>
            {(fid) => <input id={fid} type="number" min={1} value={form.memoryLimitMb} onChange={(e) => set('memoryLimitMb', e.target.value)} />}
          </Field>
        </div>

        <fieldset className="fieldset">
          <legend>Guruhlar</legend>
          {groups.data?.length === 0 && (
            <p className="muted">
              Guruh yo‘q. <Link to="/teacher/groups">Guruh yarating</Link>.
            </p>
          )}
          <div className="chips">
            {groups.data?.map((g) => (
              <label key={g.id} className={`chip${form.groupIds.includes(g.id) ? ' chip--on' : ''}`}>
                <input
                  type="checkbox"
                  checked={form.groupIds.includes(g.id)}
                  onChange={(e) =>
                    set('groupIds', e.target.checked ? [...form.groupIds, g.id] : form.groupIds.filter((x) => x !== g.id))
                  }
                />
                {g.name} <span className="muted">({g.memberCount})</span>
              </label>
            ))}
          </div>
        </fieldset>

        <div className="form-actions">
          <button type="submit" className="btn btn--primary" disabled={busy}>
            {busy ? 'Saqlanmoqda…' : assignment ? 'Saqlash' : 'Yaratish va testlarga o‘tish'}
          </button>
        </div>
      </form>

      {assignment ? (
        <>
          <TestCasesSection assignment={assignment} onChanged={refreshCounts} />
          {assignment.status !== 'Draft' && <AssignmentSubmissions assignmentId={assignment.id} />}
        </>
      ) : (
        <p className="muted">Test holatlarini topshiriq yaratilgandan keyin qo‘shasiz.</p>
      )}

      <ConfirmDialog
        open={confirmDelete}
        title="Topshiriqni o‘chirish"
        message="Qoralama topshiriq va uning barcha testlari o‘chiriladi."
        confirmLabel="O‘chirish"
        danger
        busy={busy}
        onConfirm={remove}
        onCancel={() => setConfirmDelete(false)}
      />
    </>
  )
}
