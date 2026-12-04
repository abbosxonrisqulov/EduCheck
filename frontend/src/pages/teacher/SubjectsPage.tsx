import { useState, type FormEvent } from 'react'
import { Link } from 'react-router'
import { Alert, ConfirmDialog, EmptyState, Field, Modal, PageHeader, Spinner } from '../../components/ui'
import { useAsync } from '../../hooks/useAsync'
import { useAuth } from '../../hooks/useAuth'
import { getErrorMessage } from '../../services/apiClient'
import { subjectsService } from '../../services/teachingService'
import { usersService } from '../../services/usersService'
import type { SaveSubject, Subject } from '../../types/api'
import { hasErrors, maxLength, pattern, required, validate, type Errors } from '../../utils/validation'

export function SubjectsPage() {
  const { user } = useAuth()
  const isAdmin = user?.role === 'Admin'
  const subjects = useAsync(() => subjectsService.list(), [])
  const [editing, setEditing] = useState<Subject | 'new' | null>(null)
  const [deleting, setDeleting] = useState<Subject | null>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const remove = async () => {
    if (!deleting) return
    setBusy(true)
    setError(null)
    try {
      await subjectsService.remove(deleting.id)
      subjects.reload()
    } catch (e) {
      setError(getErrorMessage(e))
    } finally {
      setBusy(false)
      setDeleting(null)
    }
  }

  return (
    <>
      <PageHeader
        title={isAdmin ? 'Fanlar' : 'Mening fanlarim'}
        subtitle={isAdmin ? 'Barcha o‘qituvchilarning fanlari' : 'Siz dars beradigan fanlar'}
        actions={
          <button type="button" className="btn btn--primary" onClick={() => setEditing('new')}>
            + Fan qo‘shish
          </button>
        }
      />
      <Alert>{subjects.error ?? error}</Alert>

      {subjects.loading ? (
        <Spinner />
      ) : subjects.data?.length === 0 ? (
        <EmptyState title="Hali fan yo‘q">
          <p className="muted">Birinchi faningizni qo‘shing, so‘ng unga topshiriqlar yarating.</p>
        </EmptyState>
      ) : (
        <div className="cards">
          {subjects.data?.map((s) => (
            <article key={s.id} className="card subject-card">
              <div className="subject-card__head">
                <span className="code">{s.code}</span>
                <h2>{s.name}</h2>
              </div>
              {s.description && <p className="muted">{s.description}</p>}
              <dl className="meta">
                {isAdmin && (
                  <>
                    <dt>O‘qituvchi</dt>
                    <dd>{s.teacherName}</dd>
                  </>
                )}
                <dt>Topshiriqlar</dt>
                <dd>
                  <Link to={`/teacher/assignments?subjectId=${s.id}`}>{s.assignmentCount} ta</Link>
                </dd>
              </dl>
              <div className="card__actions">
                <Link to={`/teacher/assignments/new?subjectId=${s.id}`} className="btn btn--ghost btn--sm">
                  + Topshiriq
                </Link>
                <button type="button" className="btn btn--ghost btn--sm" onClick={() => setEditing(s)}>
                  Tahrirlash
                </button>
                <button type="button" className="btn btn--ghost btn--sm btn--danger-text" onClick={() => setDeleting(s)}>
                  O‘chirish
                </button>
              </div>
            </article>
          ))}
        </div>
      )}

      {editing && (
        <SubjectModal
          subject={editing === 'new' ? null : editing}
          isAdmin={isAdmin}
          onClose={() => setEditing(null)}
          onSaved={() => {
            setEditing(null)
            subjects.reload()
          }}
        />
      )}

      <ConfirmDialog
        open={deleting !== null}
        title="Fanni o‘chirish"
        message={`"${deleting?.name}" fani o‘chiriladi. Fanda topshiriq bo‘lsa, o‘chirib bo‘lmaydi.`}
        confirmLabel="O‘chirish"
        danger
        busy={busy}
        onConfirm={remove}
        onCancel={() => setDeleting(null)}
      />
    </>
  )
}

type Form = { name: string; code: string; description: string; teacherId: string }

function SubjectModal({
  subject,
  isAdmin,
  onClose,
  onSaved,
}: {
  subject: Subject | null
  isAdmin: boolean
  onClose: () => void
  onSaved: () => void
}) {
  const [form, setForm] = useState<Form>({
    name: subject?.name ?? '',
    code: subject?.code ?? '',
    description: subject?.description ?? '',
    teacherId: subject?.teacherId ?? '',
  })
  const [errors, setErrors] = useState<Errors<Form>>({})
  const [serverError, setServerError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const teachers = useAsync(
    () => (isAdmin ? usersService.list({ role: 'Teacher', isActive: true, pageSize: 100 }) : Promise.resolve(null)),
    [isAdmin],
  )

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    const v = validate(form, {
      name: [required, maxLength(200)],
      code: [required, pattern(/^[A-Za-z0-9\-_.]{2,32}$/, '2–32 belgi: lotin harflari, raqamlar, - _ .')],
      description: [maxLength(2000)],
      ...(isAdmin ? { teacherId: [required] } : {}),
    })
    setErrors(v)
    if (hasErrors(v)) return

    const payload: SaveSubject = {
      name: form.name.trim(),
      code: form.code.trim(),
      description: form.description.trim() || null,
      teacherId: isAdmin ? form.teacherId : null,
    }
    setBusy(true)
    setServerError(null)
    try {
      if (subject) await subjectsService.update(subject.id, payload)
      else await subjectsService.create(payload)
      onSaved()
    } catch (err) {
      setServerError(getErrorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Modal title={subject ? 'Fanni tahrirlash' : 'Yangi fan'} open onClose={onClose}>
      <form onSubmit={submit} noValidate>
        <Alert>{serverError}</Alert>
        <Field label="Nomi" error={errors.name}>
          {(id) => <input id={id} value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })} placeholder="Dasturlash asoslari" />}
        </Field>
        <Field label="Kodi" error={errors.code} hint="Unikal qisqa kod, masalan CS101">
          {(id) => <input id={id} value={form.code} onChange={(e) => setForm({ ...form, code: e.target.value.toUpperCase() })} placeholder="CS101" />}
        </Field>
        <Field label="Tavsif" error={errors.description}>
          {(id) => <textarea id={id} rows={3} value={form.description} onChange={(e) => setForm({ ...form, description: e.target.value })} />}
        </Field>
        {isAdmin && (
          <Field label="O‘qituvchi" error={errors.teacherId ?? teachers.error ?? undefined}>
            {(id) => (
              <select id={id} value={form.teacherId} onChange={(e) => setForm({ ...form, teacherId: e.target.value })}>
                <option value="">— tanlang —</option>
                {teachers.data?.items.map((t) => (
                  <option key={t.id} value={t.id}>
                    {t.lastName} {t.firstName} ({t.email})
                  </option>
                ))}
              </select>
            )}
          </Field>
        )}
        <div className="form-actions">
          <button type="button" className="btn btn--ghost" onClick={onClose}>
            Bekor qilish
          </button>
          <button type="submit" className="btn btn--primary" disabled={busy}>
            {busy ? 'Saqlanmoqda…' : 'Saqlash'}
          </button>
        </div>
      </form>
    </Modal>
  )
}
