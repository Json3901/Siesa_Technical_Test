/** Health status reported by the backend (`/api/health`). */
export type SystemHealthStatus = 'Healthy' | 'Degraded' | 'Unhealthy'

export interface SystemHealth {
  status: SystemHealthStatus
  checkedAt: Date
}

/** The system is operational only when every dependency (API and database) is healthy. */
export const isOperational = (health: SystemHealth): boolean => health.status === 'Healthy'
