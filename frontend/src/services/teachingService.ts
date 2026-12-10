import type {
  Assignment,
  AssignmentStatus,
  Group,
  GroupDetails,
  SaveAssignment,
  SaveGroup,
  SaveSubject,
  SaveTestCase,
  Subject,
  TestCase,
} from '../types/api'
import { api } from './apiClient'

export const subjectsService = {
  list: () => api.get<Subject[]>('/subjects').then((r) => r.data),
  create: (input: SaveSubject) => api.post<Subject>('/subjects', input).then((r) => r.data),
  update: (id: string, input: SaveSubject) => api.put<Subject>(`/subjects/${id}`, input).then((r) => r.data),
  remove: (id: string) => api.delete(`/subjects/${id}`),
}

export const groupsService = {
  list: () => api.get<Group[]>('/groups').then((r) => r.data),
  get: (id: string) => api.get<GroupDetails>(`/groups/${id}`).then((r) => r.data),
  create: (input: SaveGroup) => api.post<Group>('/groups', input).then((r) => r.data),
  update: (id: string, input: SaveGroup) => api.put<Group>(`/groups/${id}`, input).then((r) => r.data),
  remove: (id: string) => api.delete(`/groups/${id}`),
  addMembers: (id: string, studentIds: string[]) =>
    api.post<GroupDetails>(`/groups/${id}/members`, { studentIds }).then((r) => r.data),
  removeMember: (id: string, userId: string) => api.delete(`/groups/${id}/members/${userId}`),
}

export const assignmentsService = {
  list: (params: { subjectId?: string; status?: AssignmentStatus | '' } = {}) =>
    api
      .get<Assignment[]>('/assignments', {
        params: Object.fromEntries(Object.entries(params).filter(([, v]) => v)),
      })
      .then((r) => r.data),
  get: (id: string) => api.get<Assignment>(`/assignments/${id}`).then((r) => r.data),
  create: (input: SaveAssignment) => api.post<Assignment>('/assignments', input).then((r) => r.data),
  update: (id: string, input: SaveAssignment) => api.put<Assignment>(`/assignments/${id}`, input).then((r) => r.data),
  remove: (id: string) => api.delete(`/assignments/${id}`),
  publish: (id: string) => api.post<Assignment>(`/assignments/${id}/publish`).then((r) => r.data),
  close: (id: string) => api.post<Assignment>(`/assignments/${id}/close`).then((r) => r.data),
  reopen: (id: string) => api.post<Assignment>(`/assignments/${id}/reopen`).then((r) => r.data),

  listTests: (id: string) => api.get<TestCase[]>(`/assignments/${id}/test-cases`).then((r) => r.data),
  addTest: (id: string, input: SaveTestCase) =>
    api.post<TestCase>(`/assignments/${id}/test-cases`, input).then((r) => r.data),
  updateTest: (id: string, testId: string, input: SaveTestCase) =>
    api.put<TestCase>(`/assignments/${id}/test-cases/${testId}`, input).then((r) => r.data),
  removeTest: (id: string, testId: string) => api.delete(`/assignments/${id}/test-cases/${testId}`),
}
