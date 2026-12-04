import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Alert, EmptyState, PageHeader, Spinner } from '../../components/ui'
import { useAsync } from '../../hooks/useAsync'
import { useDebounce } from '../../hooks/useDebounce'
import { auditService } from '../../services/auditService'
import { formatDateTime } from '../../utils/format'

const PAGE_SIZE = 50

/** Administrator: audit jurnali (faqat o'qish). */
export function AuditLogPage() {
  const { t } = useTranslation()
  const [action, setAction] = useState('')
  const [page, setPage] = useState(1)
  const debounced = useDebounce(action.trim(), 400)
  const logs = useAsync(() => auditService.list({ action: debounced || undefined, page, pageSize: PAGE_SIZE }), [debounced, page])
  const data = logs.data
  const pages = data ? Math.max(1, Math.ceil(data.total / PAGE_SIZE)) : 1

  return (
    <>
      <PageHeader title={t('audit.title')} subtitle={t('audit.subtitle')} />
      <div className="toolbar">
        <input
          value={action}
          onChange={(e) => {
            setAction(e.target.value)
            setPage(1)
          }}
          placeholder={t('audit.action')}
          aria-label={t('audit.action')}
        />
        {data && <span className="muted small">{t('audit.total', { count: data.total })}</span>}
      </div>
      <Alert>{logs.error}</Alert>
      {logs.loading && !data ? (
        <Spinner />
      ) : !data?.items.length ? (
        <EmptyState title={t('audit.empty')} />
      ) : (
        <section className="card">
          <div className="table-wrap">
            <table className="table">
              <thead>
                <tr>
                  <th>{t('audit.time')}</th>
                  <th>{t('audit.user')}</th>
                  <th>{t('audit.action')}</th>
                  <th>{t('audit.entity')}</th>
                  <th>{t('audit.details')}</th>
                  <th>{t('audit.ip')}</th>
                </tr>
              </thead>
              <tbody>
                {data.items.map((l) => (
                  <tr key={l.id}>
                    <td data-label={t('audit.time')}>{formatDateTime(l.createdAtUtc)}</td>
                    <td data-label={t('audit.user')}>{l.userEmail ?? <span className="muted">{t('audit.system')}</span>}</td>
                    <td data-label={t('audit.action')}>
                      <code>{l.action}</code>
                    </td>
                    <td data-label={t('audit.entity')} className="small">
                      {l.entityName}
                      {l.entityId && <div className="muted mono">{l.entityId.slice(0, 8)}…</div>}
                    </td>
                    <td data-label={t('audit.details')} className="small mono">
                      {l.details}
                    </td>
                    <td data-label={t('audit.ip')} className="small">
                      {l.ipAddress}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          {pages > 1 && (
            <div className="pager">
              <button type="button" className="btn btn--ghost btn--sm" disabled={page <= 1} onClick={() => setPage(page - 1)}>
                {t('notifications.prev')}
              </button>
              <span className="muted small">{t('notifications.page', { page, pages })}</span>
              <button type="button" className="btn btn--ghost btn--sm" disabled={page >= pages} onClick={() => setPage(page + 1)}>
                {t('notifications.next')}
              </button>
            </div>
          )}
        </section>
      )}
    </>
  )
}
