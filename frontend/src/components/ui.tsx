import { useEffect, useId, useRef, type ReactNode } from 'react'
import i18n from '../i18n'

export function Spinner({ label = i18n.t('common.loading') }: { label?: string }) {
  return (
    <div className="spinner" role="status">
      <span className="spinner__dot" aria-hidden /> {label}
    </div>
  )
}

export function Alert({ kind = 'error', children }: { kind?: 'error' | 'success' | 'info'; children: ReactNode }) {
  if (!children) return null
  return (
    <div className={`alert alert--${kind}`} role={kind === 'error' ? 'alert' : 'status'}>
      {children}
    </div>
  )
}

export function EmptyState({ title, children }: { title: string; children?: ReactNode }) {
  return (
    <div className="empty">
      <p className="empty__title">{title}</p>
      {children}
    </div>
  )
}

export function PageHeader({ title, subtitle, actions }: { title: string; subtitle?: ReactNode; actions?: ReactNode }) {
  return (
    <header className="page-header">
      <div>
        <h1>{title}</h1>
        {subtitle && <p className="muted">{subtitle}</p>}
      </div>
      {actions && <div className="page-header__actions">{actions}</div>}
    </header>
  )
}

export function Badge({ tone = 'neutral', children }: { tone?: 'neutral' | 'green' | 'blue' | 'amber' | 'red'; children: ReactNode }) {
  return <span className={`badge badge--${tone}`}>{children}</span>
}

interface FieldProps {
  label: string
  error?: string
  hint?: ReactNode
  children: (id: string) => ReactNode
}

/** Yorliq, xato va izoh bilan forma maydoni. */
export function Field({ label, error, hint, children }: FieldProps) {
  const id = useId()
  return (
    <div className={`field${error ? ' field--error' : ''}`}>
      <label htmlFor={id}>{label}</label>
      {children(id)}
      {error ? <span className="field__error">{error}</span> : hint && <span className="field__hint">{hint}</span>}
    </div>
  )
}

interface ModalProps {
  title: string
  open: boolean
  onClose: () => void
  children: ReactNode
  wide?: boolean
}

export function Modal({ title, open, onClose, children, wide }: ModalProps) {
  const ref = useRef<HTMLDialogElement>(null)

  useEffect(() => {
    const dialog = ref.current
    if (!dialog) return
    if (open && !dialog.open) dialog.showModal()
    if (!open && dialog.open) dialog.close()
  }, [open])

  return (
    <dialog ref={ref} className={`modal${wide ? ' modal--wide' : ''}`} onClose={onClose} onCancel={onClose}>
      {open && (
        <>
          <header className="modal__header">
            <h2>{title}</h2>
            <button type="button" className="btn btn--ghost btn--icon" onClick={onClose} aria-label={i18n.t('common.close')}>
              ×
            </button>
          </header>
          <div className="modal__body">{children}</div>
        </>
      )}
    </dialog>
  )
}

interface ConfirmProps {
  open: boolean
  title: string
  message: ReactNode
  confirmLabel?: string
  danger?: boolean
  busy?: boolean
  onConfirm: () => void
  onCancel: () => void
}

export function ConfirmDialog({ open, title, message, confirmLabel = i18n.t('common.confirm'), danger, busy, onConfirm, onCancel }: ConfirmProps) {
  return (
    <Modal title={title} open={open} onClose={onCancel}>
      <p>{message}</p>
      <div className="form-actions">
        <button type="button" className="btn btn--ghost" onClick={onCancel} disabled={busy}>
          {i18n.t('common.cancel')}
        </button>
        <button type="button" className={`btn ${danger ? 'btn--danger' : 'btn--primary'}`} onClick={onConfirm} disabled={busy}>
          {busy ? i18n.t('common.processing') : confirmLabel}
        </button>
      </div>
    </Modal>
  )
}
