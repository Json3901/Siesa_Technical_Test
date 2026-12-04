import { makeGetSystemHealth, type GetSystemHealth } from '../application/use-cases/health/getSystemHealth'
import { makeProductUseCases, type ProductUseCases } from '../application/use-cases/products/productUseCases'
import { HttpHealthGateway } from '../infrastructure/gateways/HttpHealthGateway'
import { HttpProductGateway } from '../infrastructure/gateways/HttpProductGateway'
import { HttpClient } from '../infrastructure/http/HttpClient'

/**
 * Use cases available to the presentation layer. Components depend on this contract,
 * never on concrete gateways or on fetch (dependency inversion).
 */
export interface AppDependencies {
  getSystemHealth: GetSystemHealth
  products: ProductUseCases
}

/** Composition root: wires infrastructure adapters into application use cases. */
export const createContainer = (http: HttpClient = new HttpClient()): AppDependencies => ({
  getSystemHealth: makeGetSystemHealth(new HttpHealthGateway(http)),
  products: makeProductUseCases(new HttpProductGateway(http)),
})
