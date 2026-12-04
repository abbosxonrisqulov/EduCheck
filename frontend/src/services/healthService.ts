import type { HealthStatus } from '../types/health'
import { api } from './apiClient'

export const getHealth = (signal?: AbortSignal) =>
  api.get<HealthStatus>('/health', { signal }).then((r) => r.data)
