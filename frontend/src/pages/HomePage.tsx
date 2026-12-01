import { useEffect, useState } from 'react'
import { getHealth } from '../services/healthService'
import type { HealthStatus } from '../types/health'

type State =
  | { kind: 'loading' }
  | { kind: 'ok'; data: HealthStatus }
  | { kind: 'error'; message: string }

export function HomePage() {
  const [state, setState] = useState<State>({ kind: 'loading' })

  useEffect(() => {
    const controller = new AbortController()
    getHealth(controller.signal)
      .then((data) => setState({ kind: 'ok', data }))
      .catch((error: unknown) => {
        if (controller.signal.aborted) return
        setState({ kind: 'error', message: error instanceof Error ? error.message : String(error) })
      })
    return () => controller.abort()
  }, [])

  return (
    <main className="container">
      <h1>EduCheck</h1>
      <p>Informatika uy vazifalarini avtomatik tekshirish platformasi</p>
      <section className="card">
        <h2>Backend holati</h2>
        {state.kind === 'loading' && <p>Tekshirilmoqda…</p>}
        {state.kind === 'ok' && (
          <p className="ok">
            ✅ {state.data.status} · {state.data.service} v{state.data.version} ({state.data.environment})
          </p>
        )}
        {state.kind === 'error' && <p className="error">❌ Backendga ulanib bo‘lmadi: {state.message}</p>}
      </section>
    </main>
  )
}
