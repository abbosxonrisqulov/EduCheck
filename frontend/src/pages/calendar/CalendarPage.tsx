import { useMemo, useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate } from 'react-router'
import { Alert, Badge, ConfirmDialog, Field, Modal, PageHeader, Spinner } from '../../components/ui'
import { useAsync } from '../../hooks/useAsync'
import { useAuth } from '../../hooks/useAuth'
import { getErrorMessage } from '../../services/apiClient'
import { calendarService } from '../../services/featuresService'
import { groupsService, subjectsService } from '../../services/teachingService'
import type { CalendarEventType, CalendarItem, SaveCalendarEvent } from '../../types/api'
import { calendarKindLabels } from '../../types/labels'
import { formatDateTime, fromLocalInput, toLocalInput } from '../../utils/format'
import { hasErrors, maxLength, required, validate, type Errors } from '../../utils/validation'

const eventTypes: CalendarEventType[] = ['Lesson', 'Exam', 'Reminder', 'Other']
const DAY = 24 * 60 * 60 * 1000

const sameDay = (a: Date, b: Date) => a.getFullYear() === b.getFullYear() && a.getMonth() === b.getMonth() && a.getDate() === b.getDate()

/** Oy jadvalining birinchi kuni (dushanba) va 6 haftalik kunlar ro'yxati. */
function monthGrid(year: number, month: number): Date[] {
  const first = new Date(year, month, 1)
  const offset = (first.getDay() + 6) % 7 // dushanba = 0
  const start = new Date(year, month, 1 - offset)
  return Array.from({ length: 42 }, (_, i) => new Date(start.getFullYear(), start.getMonth(), start.getDate() + i))
}

type EditorState = { mode: 'new'; date: Date } | { mode: 'edit'; item: CalendarItem } | { mode: 'view'; item: CalendarItem } | null

/** Muddatlar, darslar, imtihonlar va eslatmalar yagona kalendarda. */
export function CalendarPage() {
  const { t } = useTranslation()
  const { user } = useAuth()
  const navigate = useNavigate()
  const [today] = useState(() => new Date())
  const [cursor, setCursor] = useState({ year: today.getFullYear(), month: today.getMonth() })
  const [editor, setEditor] = useState<EditorState>(null)
  const days = useMemo(() => monthGrid(cursor.year, cursor.month), [cursor])
  const from = days[0]
  const to = new Date(days[days.length - 1].getTime() + DAY)
  const items = useAsync(() => calendarService.list(from.toISOString(), to.toISOString()), [from.getTime()])
  const isStudent = user?.role === 'Student'

  const byDay = useMemo(() => {
    const map = new Map<string, CalendarItem[]>()
    for (const item of items.data ?? []) {
      const d = new Date(item.startsAtUtc)
      const key = d.toDateString()
      map.set(key, [...(map.get(key) ?? []), item])
    }
    return map
  }, [items.data])

  const upcoming = (items.data ?? []).filter((i) => new Date(i.endsAtUtc ?? i.startsAtUtc) >= new Date(today.getTime() - 60 * 60 * 1000)).slice(0, 8)
  const months = t('calendar.months').split(',')
  const weekdays = t('calendar.weekdays').split(',')

  const shift = (delta: number) =>
    setCursor((c) => {
      const d = new Date(c.year, c.month + delta, 1)
      return { year: d.getFullYear(), month: d.getMonth() }
    })

  const openItem = (item: CalendarItem) => {
    if (item.kind === 'Deadline' && item.assignmentId) {
      navigate(isStudent ? `/student/assignments/${item.assignmentId}` : `/teacher/assignments/${item.assignmentId}`)
    } else {
      setEditor({ mode: item.canEdit ? 'edit' : 'view', item })
    }
  }

  return (
    <>
      <PageHeader
        title={t('calendar.title')}
        subtitle={t('calendar.subtitle')}
        actions={
          <button type="button" className="btn btn--primary" onClick={() => setEditor({ mode: 'new', date: today })}>
            {t('calendar.addEvent')}
          </button>
        }
      />
      <div className="calendar-nav">
        <button type="button" className="btn btn--ghost btn--sm" onClick={() => shift(-1)}>
          {t('calendar.prev')}
        </button>
        <h2>
          {months[cursor.month]} {cursor.year}
        </h2>
        <button type="button" className="btn btn--ghost btn--sm" onClick={() => shift(1)}>
          {t('calendar.next')}
        </button>
        <button
          type="button"
          className="btn btn--ghost btn--sm"
          onClick={() => setCursor({ year: today.getFullYear(), month: today.getMonth() })}
        >
          {t('calendar.today')}
        </button>
        {items.loading && <Spinner />}
      </div>
      <Alert>{items.error}</Alert>

      <div className="calendar-layout">
        <div className="calendar" role="grid">
          {weekdays.map((w) => (
            <div key={w} className="calendar__weekday" role="columnheader">
              {w}
            </div>
          ))}
          {days.map((day) => {
            const list = byDay.get(day.toDateString()) ?? []
            const classes = ['calendar__day']
            if (day.getMonth() !== cursor.month) classes.push('calendar__day--other')
            if (sameDay(day, today)) classes.push('calendar__day--today')
            return (
              <div
                key={day.toISOString()}
                className={classes.join(' ')}
                role="gridcell"
                onClick={() => setEditor({ mode: 'new', date: day })}
              >
                <span className="calendar__date">{day.getDate()}</span>
                {list.slice(0, 3).map((item) => (
                  <button
                    key={item.id}
                    type="button"
                    className={`calendar__item kind--${item.kind}${item.completed ? ' is-done' : ''}`}
                    title={`${calendarKindLabels[item.kind]}: ${item.title}`}
                    onClick={(e) => {
                      e.stopPropagation()
                      openItem(item)
                    }}
                  >
                    {new Date(item.startsAtUtc).toTimeString().slice(0, 5)} {item.title}
                  </button>
                ))}
                {list.length > 3 && <span className="calendar__more">{t('calendar.more', { n: list.length - 3 })}</span>}
              </div>
            )
          })}
        </div>

        <aside className="card">
          <h2>{t('calendar.upcoming')}</h2>
          {upcoming.length === 0 ? (
            <p className="muted">{t('calendar.noUpcoming')}</p>
          ) : (
            <ul className="agenda">
              {upcoming.map((item) => (
                <li key={item.id}>
                  <span className={`agenda__stripe kind--${item.kind}`} aria-hidden />
                  <div>
                    <button type="button" className="link-button agenda__title" onClick={() => openItem(item)}>
                      {item.title}
                    </button>
                    <div className="muted small">
                      {calendarKindLabels[item.kind]} · {formatDateTime(item.startsAtUtc)}
                    </div>
                    <div className="muted small">
                      {[item.subjectName, item.groupName ?? (item.isPersonal ? t('calendar.personal') : null)].filter(Boolean).join(' · ')}
                    </div>
                    {item.completed != null && (
                      <Badge tone={item.completed ? 'green' : 'red'}>{item.completed ? t('calendar.done') : t('calendar.notDone')}</Badge>
                    )}
                  </div>
                </li>
              ))}
            </ul>
          )}
          <p className="muted small mt">{t('calendar.reminderHint')}</p>
        </aside>
      </div>

      <Modal
        title={editor?.mode === 'new' ? t('calendar.newEvent') : editor?.mode === 'edit' ? t('calendar.editEvent') : (editor?.item.title ?? '')}
        open={editor !== null}
        onClose={() => setEditor(null)}
      >
        {editor?.mode === 'view' && <EventDetails item={editor.item} />}
        {(editor?.mode === 'new' || editor?.mode === 'edit') && (
          <EventForm
            key={editor.mode === 'edit' ? editor.item.id : editor.date.toISOString()}
            item={editor.mode === 'edit' ? editor.item : null}
            date={editor.mode === 'new' ? editor.date : null}
            canTargetGroups={!isStudent}
            onDone={() => {
              setEditor(null)
              items.reload()
            }}
          />
        )}
      </Modal>
    </>
  )
}

function EventDetails({ item }: { item: CalendarItem }) {
  const { t } = useTranslation()
  return (
    <>
      <p>
        <Badge>{calendarKindLabels[item.kind]}</Badge> {formatDateTime(item.startsAtUtc)}
        {item.endsAtUtc && ` – ${formatDateTime(item.endsAtUtc)}`}
      </p>
      {item.description && <p className="pre-wrap">{item.description}</p>}
      <p className="muted small">{[item.subjectName, item.groupName].filter(Boolean).join(' · ')}</p>
      {item.assignmentId && <Link to={`/student/assignments/${item.assignmentId}`}>{t('calendar.open')} →</Link>}
    </>
  )
}

type Form = { title: string; description: string; type: CalendarEventType; startsAt: string; endsAt: string; groupId: string; subjectId: string }

function EventForm({
  item,
  date,
  canTargetGroups,
  onDone,
}: {
  item: CalendarItem | null
  date: Date | null
  canTargetGroups: boolean
  onDone: () => void
}) {
  const { t } = useTranslation()
  const groups = useAsync(() => (canTargetGroups ? groupsService.list() : Promise.resolve([])), [canTargetGroups])
  const subjects = useAsync(() => (canTargetGroups ? subjectsService.list() : Promise.resolve([])), [canTargetGroups])
  const [form, setForm] = useState<Form>(() => {
    if (item) {
      return {
        title: item.title,
        description: item.description ?? '',
        type: item.kind === 'Deadline' ? 'Other' : item.kind,
        startsAt: toLocalInput(item.startsAtUtc),
        endsAt: item.endsAtUtc ? toLocalInput(item.endsAtUtc) : '',
        groupId: item.groupId ?? '',
        subjectId: item.subjectId ?? '',
      }
    }
    const start = new Date(date ?? new Date())
    start.setHours(9, 0, 0, 0)
    return { title: '', description: '', type: canTargetGroups ? 'Lesson' : 'Reminder', startsAt: toLocalInput(start.toISOString()), endsAt: '', groupId: '', subjectId: '' }
  })
  const [errors, setErrors] = useState<Errors<Form>>({})
  const [serverError, setServerError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const [confirmDelete, setConfirmDelete] = useState(false)
  const set = <K extends keyof Form>(key: K, value: Form[K]) => setForm((f) => ({ ...f, [key]: value }))

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    const v = validate(form, { title: [required, maxLength(200)], description: [maxLength(2000)], startsAt: [required] })
    if (!v.startsAt && form.endsAt && new Date(form.endsAt) < new Date(form.startsAt)) v.endsAt = t('calendar.endBeforeStart')
    setErrors(v)
    if (hasErrors(v)) return
    const body: SaveCalendarEvent = {
      title: form.title.trim(),
      description: form.description.trim() || null,
      type: form.type,
      startsAtUtc: fromLocalInput(form.startsAt),
      endsAtUtc: form.endsAt ? fromLocalInput(form.endsAt) : null,
      groupId: form.groupId || null,
      subjectId: form.subjectId || null,
    }
    setBusy(true)
    setServerError(null)
    try {
      if (item?.eventId) await calendarService.update(item.eventId, body)
      else await calendarService.create(body)
      onDone()
    } catch (err) {
      setServerError(getErrorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  const remove = async () => {
    if (!item?.eventId) return
    setBusy(true)
    try {
      await calendarService.remove(item.eventId)
      onDone()
    } catch (err) {
      setServerError(getErrorMessage(err))
      setBusy(false)
      setConfirmDelete(false)
    }
  }

  return (
    <form onSubmit={submit} noValidate>
      <Alert>{serverError}</Alert>
      <Field label={t('calendar.eventTitle')} error={errors.title}>
        {(id) => <input id={id} value={form.title} onChange={(e) => set('title', e.target.value)} autoFocus />}
      </Field>
      <div className="grid-2">
        <Field label={t('calendar.type')}>
          {(id) => (
            <select id={id} value={form.type} onChange={(e) => set('type', e.target.value as CalendarEventType)}>
              {eventTypes.map((type) => (
                <option key={type} value={type}>
                  {calendarKindLabels[type]}
                </option>
              ))}
            </select>
          )}
        </Field>
        {canTargetGroups && (
          <Field label={t('calendar.group')}>
            {(id) => (
              <select id={id} value={form.groupId} onChange={(e) => set('groupId', e.target.value)}>
                <option value="">{t('calendar.personal')}</option>
                {groups.data?.map((g) => (
                  <option key={g.id} value={g.id}>
                    {g.name}
                  </option>
                ))}
              </select>
            )}
          </Field>
        )}
      </div>
      <div className="grid-2">
        <Field label={t('calendar.startsAt')} error={errors.startsAt}>
          {(id) => <input id={id} type="datetime-local" value={form.startsAt} onChange={(e) => set('startsAt', e.target.value)} />}
        </Field>
        <Field label={t('calendar.endsAt')} error={errors.endsAt}>
          {(id) => <input id={id} type="datetime-local" value={form.endsAt} onChange={(e) => set('endsAt', e.target.value)} />}
        </Field>
      </div>
      {canTargetGroups && (
        <Field label={t('calendar.subject')}>
          {(id) => (
            <select id={id} value={form.subjectId} onChange={(e) => set('subjectId', e.target.value)}>
              <option value="">{t('calendar.noSubject')}</option>
              {subjects.data?.map((s) => (
                <option key={s.id} value={s.id}>
                  {s.name}
                </option>
              ))}
            </select>
          )}
        </Field>
      )}
      <Field label={t('calendar.description')} error={errors.description} hint={t('calendar.reminderHint')}>
        {(id) => <textarea id={id} rows={3} value={form.description} onChange={(e) => set('description', e.target.value)} />}
      </Field>
      <div className="form-actions">
        {item?.eventId && (
          <button type="button" className="btn btn--danger" onClick={() => setConfirmDelete(true)} disabled={busy}>
            {t('calendar.delete')}
          </button>
        )}
        <button type="submit" className="btn btn--primary" disabled={busy}>
          {busy ? t('common.processing') : t('common.save')}
        </button>
      </div>
      <ConfirmDialog
        open={confirmDelete}
        title={t('calendar.delete')}
        message={t('calendar.deleteConfirm')}
        danger
        busy={busy}
        onConfirm={remove}
        onCancel={() => setConfirmDelete(false)}
      />
    </form>
  )
}
