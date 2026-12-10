import type {
  Analytics,
  CalendarEvent,
  CalendarItem,
  Gamification,
  SaveCalendarEvent,
  SimilarityComparison,
  SimilarityReport,
} from '../types/api'
import { api } from './apiClient'

export const analyticsService = {
  get: (params: { groupId?: string; subjectId?: string }) => api.get<Analytics>('/statistics/analytics', { params }).then((r) => r.data),
}

export const similarityService = {
  report: (assignmentId: string, minSimilarity?: number) =>
    api.get<SimilarityReport>(`/assignments/${assignmentId}/similarity`, { params: { minSimilarity } }).then((r) => r.data),
  compare: (assignmentId: string, first: string, second: string) =>
    api
      .get<SimilarityComparison>(`/assignments/${assignmentId}/similarity/compare`, { params: { first, second } })
      .then((r) => r.data),
}

export const gamificationService = {
  me: () => api.get<Gamification>('/gamification/me').then((r) => r.data),
}

export const calendarService = {
  list: (fromUtc: string, toUtc: string) => api.get<CalendarItem[]>('/calendar', { params: { from: fromUtc, to: toUtc } }).then((r) => r.data),
  create: (body: SaveCalendarEvent) => api.post<CalendarEvent>('/calendar/events', body).then((r) => r.data),
  update: (id: string, body: SaveCalendarEvent) => api.put<CalendarEvent>(`/calendar/events/${id}`, body).then((r) => r.data),
  remove: (id: string) => api.delete(`/calendar/events/${id}`),
}
