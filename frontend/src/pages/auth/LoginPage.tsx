import { useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useLocation, useNavigate } from 'react-router'
import { Alert, Field } from '../../components/ui'
import { useAuth } from '../../hooks/useAuth'
import { getErrorMessage } from '../../services/apiClient'
import { email, hasErrors, required, validate, type Errors } from '../../utils/validation'

type Form = { email: string; password: string }

export function LoginPage() {
  const { t } = useTranslation()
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
      <h1>{t('auth.loginTitle')}</h1>
      {registered && <Alert kind="success">{t('auth.registered')}</Alert>}
      <Alert>{serverError}</Alert>
      <Field label={t('auth.email')} error={errors.email}>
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
      <Field label={t('auth.password')} error={errors.password}>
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
        {busy ? t('auth.loggingIn') : t('auth.login')}
      </button>
      <p className="muted center">
        {t('auth.noAccount')} <Link to="/register">{t('auth.registerAsStudent')}</Link>
      </p>
    </form>
  )
}
