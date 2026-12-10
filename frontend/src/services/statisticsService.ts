import type { AssignmentGrades, AssignmentStatistics, GroupRating, Overview, ReportFormat, StudentStatistics } from '../types/api'
import { api } from './apiClient'

/** Faylni yuklab olish: token bilan so'raladi, keyin brauzer "Saqlash" oynasini ochadi. */
async function download(url: string, params: Record<string, string | undefined>, fallbackName: string) {
  const response = await api.get<Blob>(url, { params, responseType: 'blob' })
  const disposition = String(response.headers['content-disposition'] ?? '')
  const match = /filename\*=UTF-8''([^;]+)|filename="?([^";]+)"?/i.exec(disposition)
  const name = match ? decodeURIComponent(match[1] ?? match[2]) : fallbackName
  const href = URL.createObjectURL(response.data)
  const link = document.createElement('a')
  link.href = href
  link.download = name
  document.body.append(link)
  link.click()
  link.remove()
  URL.revokeObjectURL(href)
}

export const statisticsService = {
  overview: () => api.get<Overview>('/statistics/overview').then((r) => r.data),
  me: () => api.get<StudentStatistics>('/statistics/me').then((r) => r.data),
  assignment: (id: string) => api.get<AssignmentStatistics>(`/statistics/assignments/${id}`).then((r) => r.data),
  assignmentGrades: (id: string) => api.get<AssignmentGrades>(`/statistics/assignments/${id}/grades`).then((r) => r.data),
  groupRating: (id: string, subjectId?: string) =>
    api.get<GroupRating>(`/statistics/groups/${id}/rating`, { params: { subjectId } }).then((r) => r.data),
  exportAssignmentGrades: (id: string, format: ReportFormat) =>
    download(`/statistics/assignments/${id}/grades/export`, { format }, `baholar.${format}`),
  exportGroupRating: (id: string, format: ReportFormat, subjectId?: string) =>
    download(`/statistics/groups/${id}/rating/export`, { format, subjectId }, `reyting.${format}`),
}
