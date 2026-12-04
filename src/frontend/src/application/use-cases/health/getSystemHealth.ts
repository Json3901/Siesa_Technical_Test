import type { SystemHealth } from '../../../domain/health/SystemHealth'
import type { HealthGateway } from '../../ports/HealthGateway'

/**
 * Use case: obtain the current system health.
 * Depends only on the port, so it can be tested with a fake gateway (dependency inversion).
 */
export const makeGetSystemHealth =
  (gateway: HealthGateway) =>
  (): Promise<SystemHealth> =>
    gateway.getHealth()

export type GetSystemHealth = ReturnType<typeof makeGetSystemHealth>
