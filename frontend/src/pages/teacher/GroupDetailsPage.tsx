import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { Alert, ConfirmDialog, EmptyState, PageHeader, Spinner } from '../../components/ui'
import { useAsync } from '../../hooks/useAsync'
import { useAuth } from '../../hooks/useAuth'
import { useDebounce } from '../../hooks/useDebounce'
import { getErrorMessage } from '../../services/apiClient'
import { groupsService } from '../../services/teachingService'
import { usersService } from '../../services/usersService'
import type { GroupMember } from '../../types/api'
import { formatDateTime, fullName } from '../../utils/format'
import { GroupModal } from './GroupForm'

export function GroupDetailsPage() {
  const { id = '' } = useParams()
  const { user } = useAuth()
  const navigate = useNavigate()
  const details = useAsync(() => groupsService.get(id), [id])
  const [editing, setEditing] = useState(false)
  const [confirmDelete, setConfirmDelete] = useState(false)
  const [removing, setRemoving] = useState<GroupMember | null>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const group = details.data?.group
  const canManage = user?.role === 'Admin' || (group && group.curatorId === user?.id)

  const removeMember = async () => {
    if (!removing) return
    setBusy(true)
    setError(null)
    try {
      await groupsService.removeMember(id, removing.userId)
      details.reload()
    } catch (e) {
      setError(getErrorMessage(e))
    } finally {
      setBusy(false)
      setRemoving(null)
    }
  }

  const deleteGroup = async () => {
    setBusy(true)
    setError(null)
    try {
      await groupsService.remove(id)
      navigate('/teacher/groups', { replace: true })
    } catch (e) {
      setError(getErrorMessage(e))
      setBusy(false)
      setConfirmDelete(false)
    }
  }

  if (details.loading && !details.data) return <Spinner />
  if (details.error || !details.data || !group) return <Alert>{details.error ?? 'Guruh topilmadi'}</Alert>

  return (
    <>
      <p className="breadcrumbs">
        <Link to="/teacher/groups">← Guruhlar</Link>
      </p>
      <PageHeader
        title={group.name}
        subtitle={[group.academicYear && `${group.academicYear}-o‘quv yili`, group.curatorName && `Kurator: ${group.curatorName}`]
          .filter(Boolean)
          .join(' · ')}
        actions={
          canManage && (
            <>
              <button type="button" className="btn btn--ghost" onClick={() => setEditing(true)}>
                Tahrirlash
              </button>
              <button type="button" className="btn btn--ghost btn--danger-text" onClick={() => setConfirmDelete(true)}>
                O‘chirish
              </button>
            </>
          )
        }
      />
      {group.description && <p>{group.description}</p>}
      <Alert>{error}</Alert>
      {!canManage && <Alert kind="info">Bu guruhni faqat uning kuratori yoki administrator o‘zgartira oladi.</Alert>}

      {canManage && <AddStudents groupId={id} memberIds={details.data.members.map((m) => m.userId)} onAdded={details.setData} />}

      <section className="card">
        <h2>Talabalar ({details.data.members.length})</h2>
        {details.data.members.length === 0 ? (
          <EmptyState title="Guruhda hali talaba yo‘q" />
        ) : (
          <div className="table-wrap">
            <table className="table">
              <thead>
                <tr>
                  <th>#</th>
                  <th>F.I.Sh.</th>
                  <th>Email</th>
                  <th>Qo‘shilgan</th>
                  {canManage && <th aria-label="Amallar" />}
                </tr>
              </thead>
              <tbody>
                {details.data.members.map((m, i) => (
                  <tr key={m.userId}>
                    <td data-label="#">{i + 1}</td>
                    <td data-label="F.I.Sh.">
                      {m.lastName} {m.firstName}
                    </td>
                    <td data-label="Email">{m.email}</td>
                    <td data-label="Qo‘shilgan">{formatDateTime(m.joinedAtUtc)}</td>
                    {canManage && (
                      <td className="table__actions">
                        <button type="button" className="btn btn--ghost btn--sm btn--danger-text" onClick={() => setRemoving(m)}>
                          Chiqarish
                        </button>
                      </td>
                    )}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>

      {editing && (
        <GroupModal
          group={group}
          isAdmin={user?.role === 'Admin'}
          onClose={() => setEditing(false)}
          onSaved={() => {
            setEditing(false)
            details.reload()
          }}
        />
      )}
      <ConfirmDialog
        open={removing !== null}
        title="Talabani guruhdan chiqarish"
        message={removing ? `${fullName(removing)} guruhdan chiqariladi.` : ''}
        confirmLabel="Chiqarish"
        danger
        busy={busy}
        onConfirm={removeMember}
        onCancel={() => setRemoving(null)}
      />
      <ConfirmDialog
        open={confirmDelete}
        title="Guruhni o‘chirish"
        message={`"${group.name}" guruhi o‘chiriladi. Talabalar hisoblari saqlanadi, faqat a’zolik va topshiriq biriktirishlari o‘chadi.`}
        confirmLabel="O‘chirish"
        danger
        busy={busy}
        onConfirm={deleteGroup}
        onCancel={() => setConfirmDelete(false)}
      />
    </>
  )
}

function AddStudents({
  groupId,
  memberIds,
  onAdded,
}: {
  groupId: string
  memberIds: string[]
  onAdded: (d: Awaited<ReturnType<typeof groupsService.addMembers>>) => void
}) {
  const [search, setSearch] = useState('')
  const debounced = useDebounce(search)
  const [selected, setSelected] = useState<string[]>([])
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const results = useAsync(
    () => (debounced.trim().length >= 2 ? usersService.searchStudents(debounced) : Promise.resolve([])),
    [debounced],
  )
  const candidates = (results.data ?? []).filter((s) => !memberIds.includes(s.id))

  const toggle = (id: string) => setSelected((cur) => (cur.includes(id) ? cur.filter((x) => x !== id) : [...cur, id]))

  const add = async () => {
    setBusy(true)
    setError(null)
    try {
      onAdded(await groupsService.addMembers(groupId, selected))
      setSelected([])
      setSearch('')
    } catch (e) {
      setError(getErrorMessage(e))
    } finally {
      setBusy(false)
    }
  }

  return (
    <section className="card">
      <h2>Talaba qo‘shish</h2>
      <div className="toolbar">
        <input
          type="search"
          placeholder="Talaba ismi yoki emaili (kamida 2 harf)…"
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          aria-label="Talabani qidirish"
        />
        <button type="button" className="btn btn--primary" disabled={selected.length === 0 || busy} onClick={add}>
          {busy ? 'Qo‘shilmoqda…' : `Qo‘shish${selected.length ? ` (${selected.length})` : ''}`}
        </button>
      </div>
      <Alert>{error ?? results.error}</Alert>
      {search === debounced && debounced.trim().length >= 2 && !results.loading && candidates.length === 0 && (
        <p className="muted">Mos talaba topilmadi (yoki ular allaqachon guruhda).</p>
      )}
      {candidates.length > 0 && (
        <ul className="pick-list">
          {candidates.map((s) => (
            <li key={s.id}>
              <label className="checkbox">
                <input type="checkbox" checked={selected.includes(s.id)} onChange={() => toggle(s.id)} />
                {s.lastName} {s.firstName} <span className="muted">· {s.email}</span>
              </label>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}
