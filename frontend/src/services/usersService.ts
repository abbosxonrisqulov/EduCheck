import type { PagedResult, User, UserRole, UserSummary } from '../types/api'
import { api } from './apiClient'

export interface UserQuery {
  role?: UserRole | ''
  search?: string
  isActive?: boolean | ''
  page?: number
  pageSize?: number
}

export interface CreateUserInput {
  email: string
  password: string
  firstName: string
  lastName: string
  role: UserRole
}

const clean = (q: UserQuery) =>
  Object.fromEntries(Object.entries(q).filter(([, v]) => v !== '' && v !== undefined && v !== null))

export const usersService = {
  list: (query: UserQuery) => api.get<PagedResult<User>>('/users', { params: clean(query) }).then((r) => r.data),
  create: (input: CreateUserInput) => api.post<User>('/users', input).then((r) => r.data),
  changeRole: (id: string, role: UserRole) => api.put<User>(`/users/${id}/role`, { role }).then((r) => r.data),
  setActive: (id: string, isActive: boolean) =>
    api.put<User>(`/users/${id}/status`, { isActive }).then((r) => r.data),
  searchStudents: (search: string) =>
    api.get<UserSummary[]>('/users/students', { params: { search, limit: 20 } }).then((r) => r.data),
}
