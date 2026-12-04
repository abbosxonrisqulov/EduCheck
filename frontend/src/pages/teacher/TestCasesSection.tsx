import { useState, type FormEvent } from 'react'
import { Alert, Badge, ConfirmDialog, EmptyState, Field, Modal, Spinner } from '../../components/ui'
import { useAsync } from '../../hooks/useAsync'
import { getErrorMessage } from '../../services/apiClient'
import { assignmentsService } from '../../services/teachingService'
import type { Assignment, TestCase } from '../../types/api'
import { hasErrors, numberRange, validate, type Errors } from '../../utils/validation'

const MAX_PREVIEW = 120

const preview = (text: string) => (text.length > MAX_PREVIEW ? `${text.slice(0, MAX_PREVIEW)}…` : text)

/**
 * Test holatlari. Ochiq testlar talabaga namuna sifatida ko'rsatiladi,
 * yashirinlari esa faqat baholashda ishlatiladi va talabaga ham, AI'ga ham yuborilmaydi.
 */
export function TestCasesSection({ assignment, onChanged }: { assignment: Assignment; onChanged: () => void }) {
  const tests = useAsync(() => assignmentsService.listTests(assignment.id), [assignment.id])
  const [editing, setEditing] = useState<TestCase | 'new' | null>(null)
  const [deleting, setDeleting] = useState<TestCase | null>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const locked = assignment.status === 'Closed'
  const totalWeight = tests.data?.reduce((sum, t) => sum + t.weight, 0) ?? 0
  const points = (t: TestCase) => (totalWeight ? (assignment.maxScore * t.weight) / totalWeight : 0)

  const changed = () => {
    tests.reload()
    onChanged()
  }

  const remove = async () => {
    if (!deleting) return
    setBusy(true)
    setError(null)
    try {
      await assignmentsService.removeTest(assignment.id, deleting.id)
      changed()
    } catch (e) {
      setError(getErrorMessage(e))
    } finally {
      setBusy(false)
      setDeleting(null)
    }
  }

  return (
    <section className="card">
      <div className="section-head">
        <div>
          <h2>Test holatlari</h2>
          <p className="muted small">
            Ball test og‘irligiga mutanosib taqsimlanadi. Ochiq testlar talabaga namuna sifatida ko‘rinadi.
          </p>
        </div>
        {!locked && (
          <button type="button" className="btn btn--primary" onClick={() => setEditing('new')}>
            + Test qo‘shish
          </button>
        )}
      </div>
      {locked && <Alert kind="info">Yopilgan topshiriqning testlarini o‘zgartirib bo‘lmaydi.</Alert>}
      <Alert>{tests.error ?? error}</Alert>

      {tests.loading && !tests.data ? (
        <Spinner />
      ) : tests.data?.length === 0 ? (
        <EmptyState title="Hali test yo‘q">
          <p className="muted">Kamida bitta ochiq (namunaviy) test qo‘shing. Yashirin testlar ko‘chirib yozishning oldini oladi.</p>
        </EmptyState>
      ) : (
        <div className="table-wrap">
          <table className="table tests-table">
            <thead>
              <tr>
                <th>#</th>
                <th>Kirish</th>
                <th>Kutilgan natija</th>
                <th>Turi</th>
                <th>Og‘irlik</th>
                {!locked && <th aria-label="Amallar" />}
              </tr>
            </thead>
            <tbody>
              {tests.data?.map((t) => (
                <tr key={t.id}>
                  <td data-label="#">{t.orderIndex}</td>
                  <td data-label="Kirish">
                    <pre className="io">{preview(t.input) || <span className="muted">(bo‘sh)</span>}</pre>
                  </td>
                  <td data-label="Kutilgan natija">
                    <pre className="io">{preview(t.expectedOutput)}</pre>
                  </td>
                  <td data-label="Turi">{t.isHidden ? <Badge tone="amber">Yashirin</Badge> : <Badge tone="blue">Ochiq</Badge>}</td>
                  <td data-label="Og‘irlik">
                    {t.weight} <span className="muted small">≈ {points(t).toFixed(1)} ball</span>
                  </td>
                  {!locked && (
                    <td className="table__actions">
                      <button type="button" className="btn btn--ghost btn--sm" onClick={() => setEditing(t)}>
                        Tahrirlash
                      </button>
                      <button type="button" className="btn btn--ghost btn--sm btn--danger-text" onClick={() => setDeleting(t)}>
                        O‘chirish
                      </button>
                    </td>
                  )}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {editing && (
        <TestCaseModal
          assignmentId={assignment.id}
          testCase={editing === 'new' ? null : editing}
          onClose={() => setEditing(null)}
          onSaved={() => {
            setEditing(null)
            changed()
          }}
        />
      )}
      <ConfirmDialog
        open={deleting !== null}
        title="Testni o‘chirish"
        message={`${deleting?.orderIndex}-test o‘chiriladi.`}
        confirmLabel="O‘chirish"
        danger
        busy={busy}
        onConfirm={remove}
        onCancel={() => setDeleting(null)}
      />
    </section>
  )
}

type Form = { input: string; expectedOutput: string; isHidden: boolean; weight: string; orderIndex: string }

function TestCaseModal({
  assignmentId,
  testCase,
  onClose,
  onSaved,
}: {
  assignmentId: string
  testCase: TestCase | null
  onClose: () => void
  onSaved: () => void
}) {
  const [form, setForm] = useState<Form>({
    input: testCase?.input ?? '',
    expectedOutput: testCase?.expectedOutput ?? '',
    isHidden: testCase?.isHidden ?? false,
    weight: String(testCase?.weight ?? 1),
    orderIndex: testCase ? String(testCase.orderIndex) : '',
  })
  const [errors, setErrors] = useState<Errors<Form>>({})
  const [serverError, setServerError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    const v = validate(form, {
      weight: [numberRange(0.01, 1000)],
      ...(form.orderIndex.trim() ? { orderIndex: [numberRange(0, 10000)] } : {}),
    })
    if (!form.expectedOutput.trim()) v.expectedOutput = 'Kutilgan natijani kiriting'
    setErrors(v)
    if (hasErrors(v)) return

    const payload = {
      input: form.input,
      expectedOutput: form.expectedOutput,
      isHidden: form.isHidden,
      weight: Number(form.weight),
      orderIndex: form.orderIndex.trim() ? Number(form.orderIndex) : null,
    }
    setBusy(true)
    setServerError(null)
    try {
      if (testCase) await assignmentsService.updateTest(assignmentId, testCase.id, payload)
      else await assignmentsService.addTest(assignmentId, payload)
      onSaved()
    } catch (err) {
      setServerError(getErrorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Modal title={testCase ? `${testCase.orderIndex}-testni tahrirlash` : 'Yangi test'} open onClose={onClose} wide>
      <form onSubmit={submit} noValidate>
        <Alert>{serverError}</Alert>
        <div className="grid-2">
          <Field label="Kirish (stdin)" error={errors.input} hint="Dastur standart kirishiga beriladi">
            {(id) => (
              <textarea id={id} className="mono" rows={8} value={form.input} onChange={(e) => setForm({ ...form, input: e.target.value })} />
            )}
          </Field>
          <Field label="Kutilgan natija (stdout)" error={errors.expectedOutput}>
            {(id) => (
              <textarea
                id={id}
                className="mono"
                rows={8}
                value={form.expectedOutput}
                onChange={(e) => setForm({ ...form, expectedOutput: e.target.value })}
              />
            )}
          </Field>
        </div>
        <div className="grid-3">
          <Field label="Og‘irlik" error={errors.weight} hint="Ball ulushi">
            {(id) => (
              <input id={id} type="number" min={0.01} step={0.5} value={form.weight} onChange={(e) => setForm({ ...form, weight: e.target.value })} />
            )}
          </Field>
          <Field label="Tartib raqami" error={errors.orderIndex} hint="Bo‘sh qoldirilsa, oxiriga qo‘shiladi">
            {(id) => (
              <input id={id} type="number" min={0} value={form.orderIndex} onChange={(e) => setForm({ ...form, orderIndex: e.target.value })} />
            )}
          </Field>
          <div className="field">
            <span className="field__label-spacer" />
            <label className="checkbox">
              <input type="checkbox" checked={form.isHidden} onChange={(e) => setForm({ ...form, isHidden: e.target.checked })} />
              Yashirin test (talabaga ko‘rsatilmaydi)
            </label>
          </div>
        </div>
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
