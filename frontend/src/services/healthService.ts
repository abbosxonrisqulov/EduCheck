import type { HealthStatus } from '../types/health'
import { apiGet } from './apiClient'

export const getHealth = (signal?: AbortSignal) => apiGet<HealthStatus>('/api/v1/health', signal)
