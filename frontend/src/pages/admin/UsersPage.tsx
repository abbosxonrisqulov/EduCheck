import { useState, type FormEvent } from 'react'
import { Alert, Badge, ConfirmDialog, EmptyState, Field, Modal, PageHeader, Spinner } from '../../components/ui'
import { useAsync } from '../../hooks/useAsync'
import { useAuth } from '../../hooks/useAuth'
import { useDebounce } from '../../hooks/useDebounce'
import { getErrorMessage } from '../../services/apiClient'
import { usersService, type CreateUserInput } from '../../services/usersService'
import type { User, UserRole } from '../../types/api'
import { roleLabels } from '../../types/labels'
import { formatDateTime } from '../../utils/format'
import { email, hasErrors, maxLength, password, required, validate, type Errors } from '../../utils/validation'

const PAGE_SIZE = 20
const roles: UserRole[] = ['Admin', 'Teacher', 'Student']

export function UsersPage() {
  const { user: me } = useAuth()
  const [search, setSearch] = useState('')
  const [role, setRole] = useState<UserRole | ''>('')
  const [status, setStatus] = useState<'' | 'true' | 'false'>('')
  const [page, setPage] = useState(1)
  const debouncedSearch = useDebounce(search)

  const users = useAsync(
    () =>
      usersService.list({
        search: debouncedSearch,
        role,
        isActive: status === '' ? '' : status === 'true',
        page,
        pageSize: PAGE_SIZE,
      }),
    [debouncedSearch, role, status, page],
  )

  const [createOpen, setCreateOpen] = useState(false)
  const [toggleTarget, setToggleTarget] = useState<User | null>(null)
  const [busy, setBusy] = useState(false)
  const [actionError, setActionError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)

  const replaceUser = (updated: User) => {
    if (!users.data) return
    users.setData({ ...users.data, items: users.data.items.map((u) => (u.id === updated.id ? updated : u)) })
  }

  const changeRole = async (target: User, newRole: UserRole) => {
    setActionError(null)
    setNotice(null)
    try {
      replaceUser(await usersService.changeRole(target.id, newRole))
      setNotice(`${target.firstName} ${target.lastName}: rol "${roleLabels[newRole]}" ga o‘zgartirildi. U qayta kirishi kerak.`)
    } catch (e) {
      setActionError(getErrorMessage(e))
    }
  }

  const toggleActive = async () => {
    if (!toggleTarget) return
    setBusy(true)
    setActionError(null)
    try {
      replaceUser(await usersService.setActive(toggleTarget.id, !toggleTarget.isActive))
      setToggleTarget(null)
    } catch (e) {
      setActionError(getErrorMessage(e))
      setToggleTarget(null)
    } finally {
      setBusy(false)
    }
  }

  const totalPages = users.data ? Math.max(1, Math.ceil(users.data.total / PAGE_SIZE)) : 1

  return (
    <>
      <PageHeader
        title="Foydalanuvchilar"
        subtitle={users.data ? `Jami: ${users.data.total}` : undefined}
        actions={
          <button type="button" className="btn btn--primary" onClick={() => setCreateOpen(true)}>
            + Foydalanuvchi qo‘shish
          </button>
        }
      />

      <div className="toolbar">
        <input
          type="search"
          placeholder="Ism, familiya yoki email…"
          value={search}
          onChange={(e) => {
            setSearch(e.target.value)
            setPage(1)
          }}
          aria-label="Qidirish"
        />
        <select
          value={role}
          onChange={(e) => {
            setRole(e.target.value as UserRole | '')
            setPage(1)
          }}
          aria-label="Rol"
        >
          <option value="">Barcha rollar</option>
          {roles.map((r) => (
            <option key={r} value={r}>
              {roleLabels[r]}
            </option>
          ))}
        </select>
        <select
          value={status}
          onChange={(e) => {
            setStatus(e.target.value as '' | 'true' | 'false')
            setPage(1)
          }}
          aria-label="Holat"
        >
          <option value="">Barcha holatlar</option>
          <option value="true">Faol</option>
          <option value="false">Bloklangan</option>
        </select>
      </div>

      <Alert>{users.error ?? actionError}</Alert>
      <Alert kind="success">{notice}</Alert>

      {users.loading && !users.data ? (
        <Spinner />
      ) : users.data && users.data.items.length === 0 ? (
        <EmptyState title="Foydalanuvchi topilmadi" />
      ) : (
        <div className="table-wrap">
          <table className="table">
            <thead>
              <tr>
                <th>F.I.Sh.</th>
                <th>Email</th>
                <th>Rol</th>
                <th>Holat</th>
                <th>Oxirgi kirish</th>
                <th aria-label="Amallar" />
              </tr>
            </thead>
            <tbody>
              {users.data?.items.map((u) => {
                const isMe = u.id === me?.id
                return (
                  <tr key={u.id}>
                    <td data-label="F.I.Sh.">
                      {u.lastName} {u.firstName} {isMe && <Badge tone="blue">siz</Badge>}
                    </td>
                    <td data-label="Email">{u.email}</td>
                    <td data-label="Rol">
                      <select
                        value={u.role}
                        disabled={isMe}
                        onChange={(e) => changeRole(u, e.target.value as UserRole)}
                        aria-label={`${u.email} roli`}
                      >
                        {roles.map((r) => (
                          <option key={r} value={r}>
                            {roleLabels[r]}
                          </option>
                        ))}
                      </select>
                    </td>
                    <td data-label="Holat">
                      {u.isActive ? <Badge tone="green">Faol</Badge> : <Badge tone="red">Bloklangan</Badge>}
                    </td>
                    <td data-label="Oxirgi kirish">{formatDateTime(u.lastLoginAtUtc)}</td>
                    <td className="table__actions">
                      {!isMe && (
                        <button type="button" className="btn btn--ghost btn--sm" onClick={() => setToggleTarget(u)}>
                          {u.isActive ? 'Bloklash' : 'Faollashtirish'}
                        </button>
                      )}
                    </td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>
      )}

      {totalPages > 1 && (
        <div className="pagination">
          <button type="button" className="btn btn--ghost btn--sm" disabled={page <= 1} onClick={() => setPage(page - 1)}>
            ← Oldingi
          </button>
          <span>
            {page} / {totalPages}
          </span>
          <button
            type="button"
            className="btn btn--ghost btn--sm"
            disabled={page >= totalPages}
            onClick={() => setPage(page + 1)}
          >
            Keyingi →
          </button>
        </div>
      )}

      <CreateUserModal
        open={createOpen}
        onClose={() => setCreateOpen(false)}
        onCreated={(u) => {
          setCreateOpen(false)
          setNotice(`${u.firstName} ${u.lastName} (${roleLabels[u.role]}) yaratildi.`)
          users.reload()
        }}
      />

      <ConfirmDialog
        open={toggleTarget !== null}
        title={toggleTarget?.isActive ? 'Hisobni bloklash' : 'Hisobni faollashtirish'}
        message={
          toggleTarget?.isActive
            ? `${toggleTarget.firstName} ${toggleTarget.lastName} tizimga kira olmaydi va barcha sessiyalari tugatiladi.`
            : `${toggleTarget?.firstName} ${toggleTarget?.lastName} yana tizimga kira oladi.`
        }
        confirmLabel={toggleTarget?.isActive ? 'Bloklash' : 'Faollashtirish'}
        danger={toggleTarget?.isActive}
        busy={busy}
        onConfirm={toggleActive}
        onCancel={() => setToggleTarget(null)}
      />
    </>
  )
}

const emptyForm: CreateUserInput = { email: '', password: '', firstName: '', lastName: '', role: 'Teacher' }

function CreateUserModal({ open, onClose, onCreated }: { open: boolean; onClose: () => void; onCreated: (u: User) => void }) {
  const [form, setForm] = useState<CreateUserInput>(emptyForm)
  const [errors, setErrors] = useState<Errors<CreateUserInput>>({})
  const [serverError, setServerError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const close = () => {
    setForm(emptyForm)
    setErrors({})
    setServerError(null)
    onClose()
  }

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    const v = validate(form, {
      firstName: [required, maxLength(100)],
      lastName: [required, maxLength(100)],
      email: [required, email, maxLength(256)],
      password: [required, password],
    })
    setErrors(v)
    if (hasErrors(v)) return

    setBusy(true)
    setServerError(null)
    try {
      const created = await usersService.create({ ...form, email: form.email.trim() })
      setForm(emptyForm)
      onCreated(created)
    } catch (err) {
      setServerError(getErrorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Modal title="Yangi foydalanuvchi" open={open} onClose={close}>
      <form onSubmit={submit} noValidate>
        <Alert>{serverError}</Alert>
        <div className="grid-2">
          <Field label="Ism" error={errors.firstName}>
            {(id) => <input id={id} value={form.firstName} onChange={(e) => setForm({ ...form, firstName: e.target.value })} />}
          </Field>
          <Field label="Familiya" error={errors.lastName}>
            {(id) => <input id={id} value={form.lastName} onChange={(e) => setForm({ ...form, lastName: e.target.value })} />}
          </Field>
        </div>
        <Field label="Email" error={errors.email}>
          {(id) => <input id={id} type="email" value={form.email} onChange={(e) => setForm({ ...form, email: e.target.value })} />}
        </Field>
        <Field label="Boshlang‘ich parol" error={errors.password} hint="Kamida 8 belgi, harf va raqam. Foydalanuvchiga xavfsiz yo‘l bilan yetkazing.">
          {(id) => (
            <input id={id} type="text" autoComplete="off" value={form.password} onChange={(e) => setForm({ ...form, password: e.target.value })} />
          )}
        </Field>
        <Field label="Rol">
          {(id) => (
            <select id={id} value={form.role} onChange={(e) => setForm({ ...form, role: e.target.value as UserRole })}>
              {roles.map((r) => (
                <option key={r} value={r}>
                  {roleLabels[r]}
                </option>
              ))}
            </select>
          )}
        </Field>
        <div className="form-actions">
          <button type="button" className="btn btn--ghost" onClick={close}>
            Bekor qilish
          </button>
          <button type="submit" className="btn btn--primary" disabled={busy}>
            {busy ? 'Saqlanmoqda…' : 'Yaratish'}
          </button>
        </div>
      </form>
    </Modal>
  )
}
