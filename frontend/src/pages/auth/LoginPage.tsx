import { useState, type FormEvent } from 'react'
import { Link, useLocation, useNavigate } from 'react-router'
import { Alert, Field } from '../../components/ui'
import { useAuth } from '../../hooks/useAuth'
import { getErrorMessage } from '../../services/apiClient'
import { email, hasErrors, required, validate, type Errors } from '../../utils/validation'

type Form = { email: string; password: string }

export function LoginPage() {
  const { login } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [form, setForm] = useState<Form>({ email: '', password: '' })
  const [errors, setErrors] = useState<Errors<Form>>({})
  const [serverError, setServerError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const registered = (location.state as { registered?: boolean } | null)?.registered

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    const v = validate(form, { email: [required, email], password: [required] })
    setErrors(v)
    if (hasErrors(v)) return

    setBusy(true)
    setServerError(null)
    try {
      await login(form.email, form.password)
      const from = (location.state as { from?: string } | null)?.from
      navigate(from && from !== '/login' ? from : '/', { replace: true })
    } catch (err) {
      setServerError(getErrorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  return (
    <form onSubmit={submit} noValidate>
      <h1>Tizimga kirish</h1>
      {registered && <Alert kind="success">Ro‘yxatdan o‘tdingiz. Endi tizimga kiring.</Alert>}
      <Alert>{serverError}</Alert>
      <Field label="Email" error={errors.email}>
        {(id) => (
          <input
            id={id}
            type="email"
            autoComplete="username"
            value={form.email}
            onChange={(e) => setForm({ ...form, email: e.target.value })}
            autoFocus
          />
        )}
      </Field>
      <Field label="Parol" error={errors.password}>
        {(id) => (
          <input
            id={id}
            type="password"
            autoComplete="current-password"
            value={form.password}
            onChange={(e) => setForm({ ...form, password: e.target.value })}
          />
        )}
      </Field>
      <button type="submit" className="btn btn--primary btn--block" disabled={busy}>
        {busy ? 'Kirilmoqda…' : 'Kirish'}
      </button>
      <p className="muted center">
        Hisobingiz yo‘qmi? <Link to="/register">Talaba sifatida ro‘yxatdan o‘ting</Link>
      </p>
    </form>
  )
}
