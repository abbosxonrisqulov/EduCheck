import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { Alert, Badge, EmptyState, PageHeader, Spinner } from '../../components/ui'
import { useAsync } from '../../hooks/useAsync'
import { getErrorMessage } from '../../services/apiClient'
import { notificationsService } from '../../services/notificationsService'
import type { AppNotification } from '../../types/api'
import { notificationTypeLabels } from '../../types/labels'
import { formatDateTime } from '../../utils/format'

const PAGE_SIZE = 20

const typeTone = {
  System: 'neutral',
  AssignmentPublished: 'blue',
  DeadlineReminder: 'amber',
  SubmissionGraded: 'green',
  FeedbackReady: 'blue',
  EventReminder: 'amber',
} as const

export function NotificationsPage() {
  const { t } = useTranslation()
  const [page, setPage] = useState(1)
  const [unreadOnly, setUnreadOnly] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const list = useAsync(() => notificationsService.list(page, unreadOnly, PAGE_SIZE), [page, unreadOnly])
  const data = list.data
  const pages = data ? Math.max(1, Math.ceil(data.total / PAGE_SIZE)) : 1

  const act = async (action: () => Promise<unknown>) => {
    setError(null)
    try {
      await action()
      list.reload()
    } catch (e) {
      setError(getErrorMessage(e))
    }
  }

  return (
    <>
      <PageHeader
        title={t('notifications.title')}
        subtitle={data ? `${t('notifications.subtitle')} · ${t('notifications.unread', { count: data.unreadCount })}` : t('notifications.subtitle')}
        actions={
          <button type="button" className="btn btn--ghost" disabled={!data?.unreadCount} onClick={() => act(notificationsService.markAllRead)}>
            {t('notifications.markAllRead')}
          </button>
        }
      />
      <div className="toolbar">
        <label className="checkbox">
          <input
            type="checkbox"
            checked={unreadOnly}
            onChange={(e) => {
              setUnreadOnly(e.target.checked)
              setPage(1)
            }}
          />{' '}
          {t('notifications.unreadOnly')}
        </label>
      </div>
      <Alert>{error ?? list.error}</Alert>
      {list.loading && !data ? (
        <Spinner />
      ) : !data?.items.length ? (
        <EmptyState title={t('notifications.empty')} />
      ) : (
        <section className="card">
          {data.items.map((n) => (
            <NotificationItem key={n.id} n={n} onRead={() => act(() => notificationsService.markRead(n.id))} />
          ))}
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

function NotificationItem({ n, onRead }: { n: AppNotification; onRead: () => void }) {
  const { t } = useTranslation()
  return (
    <article className={`notification${n.isRead ? '' : ' notification--unread'}`}>
      <div className="notification__body">
        <p className="notification__title">
          <Badge tone={typeTone[n.type]}>{notificationTypeLabels[n.type]}</Badge> {n.title}
        </p>
        <p className="notification__message">{n.message}</p>
        <span className="muted small">{formatDateTime(n.createdAtUtc)}</span>
      </div>
      <div className="notification__actions">
        {n.link && (
          <Link to={n.link} className="btn btn--ghost btn--sm" onClick={() => !n.isRead && onRead()}>
            {t('notifications.open')}
          </Link>
        )}
        {!n.isRead && (
          <button type="button" className="btn btn--ghost btn--sm" onClick={onRead}>
            {t('notifications.markRead')}
          </button>
        )}
      </div>
    </article>
  )
}
