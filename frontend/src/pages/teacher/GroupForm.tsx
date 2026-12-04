import { useState, type FormEvent } from 'react'
import { Alert, Field, Modal } from '../../components/ui'
import { useAsync } from '../../hooks/useAsync'
import { getErrorMessage } from '../../services/apiClient'
import { groupsService } from '../../services/teachingService'
import { usersService } from '../../services/usersService'
import type { Group } from '../../types/api'
import { hasErrors, maxLength, numberRange, required, validate, type Errors } from '../../utils/validation'

type Form = { name: string; description: string; academicYear: string; curatorId: string }

/** Guruh yaratish/tahrirlash oynasi. Kuratorni faqat Admin tanlaydi. */
export function GroupModal({
  group,
  isAdmin,
  onClose,
  onSaved,
}: {
  group: Group | null
  isAdmin: boolean
  onClose: () => void
  onSaved: (g: Group) => void
}) {
  const [form, setForm] = useState<Form>(() => ({
    name: group?.name ?? '',
    description: group?.description ?? '',
    academicYear: group?.academicYear?.toString() ?? String(new Date().getFullYear()),
    curatorId: group?.curatorId ?? '',
  }))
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
      name: [required, maxLength(100)],
      description: [maxLength(1000)],
      ...(form.academicYear.trim() ? { academicYear: [numberRange(2000, 2100)] } : {}),
    })
    setErrors(v)
    if (hasErrors(v)) return

    const payload = {
      name: form.name.trim(),
      description: form.description.trim() || null,
      academicYear: form.academicYear.trim() ? Number(form.academicYear) : null,
      curatorId: isAdmin ? form.curatorId || null : (group?.curatorId ?? null),
    }
    setBusy(true)
    setServerError(null)
    try {
      onSaved(group ? await groupsService.update(group.id, payload) : await groupsService.create(payload))
    } catch (err) {
      setServerError(getErrorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Modal title={group ? 'Guruhni tahrirlash' : 'Yangi guruh'} open onClose={onClose}>
      <form onSubmit={submit} noValidate>
        <Alert>{serverError}</Alert>
        <div className="grid-2">
          <Field label="Nomi" error={errors.name}>
            {(id) => <input id={id} value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })} placeholder="IT-21" />}
          </Field>
          <Field label="O‘quv yili" error={errors.academicYear}>
            {(id) => (
              <input id={id} type="number" value={form.academicYear} onChange={(e) => setForm({ ...form, academicYear: e.target.value })} />
            )}
          </Field>
        </div>
        <Field label="Tavsif" error={errors.description}>
          {(id) => <textarea id={id} rows={2} value={form.description} onChange={(e) => setForm({ ...form, description: e.target.value })} />}
        </Field>
        {isAdmin && (
          <Field label="Kurator (o‘qituvchi)" hint="Guruhni va uning a’zolarini faqat kurator yoki administrator o‘zgartiradi">
            {(id) => (
              <select id={id} value={form.curatorId} onChange={(e) => setForm({ ...form, curatorId: e.target.value })}>
                <option value="">— kuratorsiz —</option>
                {teachers.data?.items.map((t) => (
                  <option key={t.id} value={t.id}>
                    {t.lastName} {t.firstName}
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
