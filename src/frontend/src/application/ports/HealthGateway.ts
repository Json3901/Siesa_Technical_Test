import type { SystemHealth } from '../../domain/health/SystemHealth'

/** Port: how the application obtains the backend health. Implemented in the infrastructure layer. */
export interface HealthGateway {
  getHealth(): Promise<SystemHealth>
}
