import { useCallback, useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useLocation } from 'react-router'
import { usePolling } from '../hooks/usePolling'
import { NOTIFICATIONS_CHANGED, notificationsService } from '../services/notificationsService'

/** Yuqori paneldagi qo'ng'iroqcha: o'qilmagan bildirishnomalar soni (har 30 soniyada yangilanadi). */
export function NotificationBell() {
  const { t } = useTranslation()
  const location = useLocation()
  const [count, setCount] = useState(0)

  const load = useCallback(() => {
    notificationsService
      .unreadCount()
      .then(setCount)
      .catch(() => undefined) // Hisoblagich ishlamasa ham interfeys ishlayveradi.
  }, [])

  // Sahifa almashganda ham yangilanadi (masalan, bildirishnomalar o'qilgandan keyin).
  useEffect(load, [load, location.pathname])
  useEffect(() => {
    window.addEventListener(NOTIFICATIONS_CHANGED, load)
    return () => window.removeEventListener(NOTIFICATIONS_CHANGED, load)
  }, [load])
  usePolling(load, true, 30_000)

  return (
    <Link to="/notifications" className="bell" aria-label={t('notifications.bell', { count })} title={t('nav.notifications')}>
      <span aria-hidden>🔔</span>
      {count > 0 && <span className="bell__count">{count > 99 ? '99+' : count}</span>}
    </Link>
  )
}
