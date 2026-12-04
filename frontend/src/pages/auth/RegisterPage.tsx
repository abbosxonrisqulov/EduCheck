import { useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate } from 'react-router'
import { Alert, Field } from '../../components/ui'
import { getErrorMessage } from '../../services/apiClient'
import { authService } from '../../services/authService'
import { email, hasErrors, maxLength, password, required, validate, type Errors } from '../../utils/validation'

type Form = { firstName: string; lastName: string; email: string; password: string; confirm: string }

export function RegisterPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const [form, setForm] = useState<Form>({ firstName: '', lastName: '', email: '', password: '', confirm: '' })
  const [errors, setErrors] = useState<Errors<Form>>({})
  const [serverError, setServerError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const set = (key: keyof Form) => (e: React.ChangeEvent<HTMLInputElement>) => setForm({ ...form, [key]: e.target.value })

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    const v = validate(form, {
      firstName: [required, maxLength(100)],
      lastName: [required, maxLength(100)],
      email: [required, email, maxLength(256)],
      password: [required, password],
    })
    if (!v.password && form.password !== form.confirm) v.confirm = t('auth.passwordsMismatch')
    setErrors(v)
    if (hasErrors(v)) return

    setBusy(true)
    setServerError(null)
    try {
      await authService.register({
        firstName: form.firstName.trim(),
        lastName: form.lastName.trim(),
        email: form.email.trim(),
        password: form.password,
      })
      navigate('/login', { replace: true, state: { registered: true } })
    } catch (err) {
      setServerError(getErrorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  return (
    <form onSubmit={submit} noValidate>
      <h1>{t('auth.registerTitle')}</h1>
      <p className="muted">{t('auth.registerHint')}</p>
      <Alert>{serverError}</Alert>
      <div className="grid-2">
        <Field label={t('auth.firstName')} error={errors.firstName}>
          {(id) => <input id={id} value={form.firstName} onChange={set('firstName')} autoComplete="given-name" />}
        </Field>
        <Field label={t('auth.lastName')} error={errors.lastName}>
          {(id) => <input id={id} value={form.lastName} onChange={set('lastName')} autoComplete="family-name" />}
        </Field>
      </div>
      <Field label={t('auth.email')} error={errors.email}>
        {(id) => <input id={id} type="email" value={form.email} onChange={set('email')} autoComplete="email" />}
      </Field>
      <Field label={t('auth.password')} error={errors.password} hint={t('auth.passwordHint')}>
        {(id) => <input id={id} type="password" value={form.password} onChange={set('password')} autoComplete="new-password" />}
      </Field>
      <Field label={t('auth.confirmPassword')} error={errors.confirm}>
        {(id) => <input id={id} type="password" value={form.confirm} onChange={set('confirm')} autoComplete="new-password" />}
      </Field>
      <button type="submit" className="btn btn--primary btn--block" disabled={busy}>
        {busy ? t('common.submitting') : t('auth.register')}
      </button>
      <p className="muted center">
        {t('auth.haveAccount')} <Link to="/login">{t('auth.login')}</Link>
      </p>
    </form>
  )
}
