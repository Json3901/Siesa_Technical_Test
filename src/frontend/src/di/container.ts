import { makeGetSystemHealth, type GetSystemHealth } from '../application/use-cases/health/getSystemHealth'
import { HttpHealthGateway } from '../infrastructure/gateways/HttpHealthGateway'
import { HttpClient } from '../infrastructure/http/HttpClient'

/**
 * Use cases available to the presentation layer. Components depend on this contract,
 * never on concrete gateways or on fetch (dependency inversion).
 */
export interface AppDependencies {
  getSystemHealth: GetSystemHealth
}

/** Composition root: wires infrastructure adapters into application use cases. */
export const createContainer = (http: HttpClient = new HttpClient()): AppDependencies => ({
  getSystemHealth: makeGetSystemHealth(new HttpHealthGateway(http)),
})
