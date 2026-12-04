import type { AuditLog, PagedResult } from '../types/api'
import { api } from './apiClient'

export const auditService = {
  list: (params: { action?: string; page?: number; pageSize?: number }) =>
    api.get<PagedResult<AuditLog>>('/audit-logs', { params }).then((r) => r.data),
}
