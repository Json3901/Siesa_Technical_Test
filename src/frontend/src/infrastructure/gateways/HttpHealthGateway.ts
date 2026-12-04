import { ApiError } from '../../application/errors/ApiError'
import type { HealthGateway } from '../../application/ports/HealthGateway'
import type { SystemHealth, SystemHealthStatus } from '../../domain/health/SystemHealth'
import type { HttpClient } from '../http/HttpClient'

const KNOWN_STATUSES: readonly SystemHealthStatus[] = ['Healthy', 'Degraded', 'Unhealthy']

/** Adapter: implements the health port over the backend `/api/health` endpoint. */
export class HttpHealthGateway implements HealthGateway {
  private readonly http: HttpClient
  private readonly now: () => Date

  constructor(http: HttpClient, now: () => Date = () => new Date()) {
    this.http = http
    this.now = now
  }

  async getHealth(): Promise<SystemHealth> {
    try {
      const body = (await this.http.getText('/api/health')).trim()
      return { status: toStatus(body), checkedAt: this.now() }
    } catch (error) {
      // ASP.NET Core answers 503 with "Unhealthy" when a dependency (the database) is down.
      if (error instanceof ApiError && error.status === 503) {
        return { status: 'Unhealthy', checkedAt: this.now() }
      }
      throw error
    }
  }
}

const toStatus = (value: string): SystemHealthStatus =>
  KNOWN_STATUSES.find((status) => status === value) ?? 'Unhealthy'
