import type { NotificationPage } from '../types/api'
import { api } from './apiClient'

/** Bildirishnomalar o'qilganda qo'ng'iroqcha hisoblagichini darhol yangilash uchun hodisa. */
export const NOTIFICATIONS_CHANGED = 'educheck:notifications-changed'
const changed = () => window.dispatchEvent(new Event(NOTIFICATIONS_CHANGED))

export const notificationsService = {
  list: (page = 1, unreadOnly = false, pageSize = 20) =>
    api.get<NotificationPage>('/notifications', { params: { page, pageSize, unreadOnly } }).then((r) => r.data),
  unreadCount: () => api.get<{ unreadCount: number }>('/notifications/unread-count').then((r) => r.data.unreadCount),
  markRead: (id: string) => api.post(`/notifications/${id}/read`).then(changed),
  markAllRead: () => api.post('/notifications/read-all').then(changed),
}
