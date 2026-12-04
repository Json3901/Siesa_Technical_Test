import { makeGetSystemHealth, type GetSystemHealth } from '../application/use-cases/health/getSystemHealth'
import { makePartnerUseCases, type PartnerUseCases } from '../application/use-cases/partners/partnerUseCases'
import { makeProductUseCases, type ProductUseCases } from '../application/use-cases/products/productUseCases'
import { makePurchaseUseCases, type PurchaseUseCases } from '../application/use-cases/purchases/purchaseUseCases'
import { makeSaleUseCases, type SaleUseCases } from '../application/use-cases/sales/saleUseCases'
import type { PartnerKind } from '../domain/catalog/Partner'
import { HttpHealthGateway } from '../infrastructure/gateways/HttpHealthGateway'
import { HttpPartnerGateway } from '../infrastructure/gateways/HttpPartnerGateway'
import { HttpProductGateway } from '../infrastructure/gateways/HttpProductGateway'
import { HttpPurchaseGateway } from '../infrastructure/gateways/HttpPurchaseGateway'
import { HttpSaleGateway } from '../infrastructure/gateways/HttpSaleGateway'
import { HttpClient } from '../infrastructure/http/HttpClient'

/**
 * Use cases available to the presentation layer. Components depend on this contract,
 * never on concrete gateways or on fetch (dependency inversion).
 */
export interface AppDependencies {
  getSystemHealth: GetSystemHealth
  products: ProductUseCases
  partners: Record<PartnerKind, PartnerUseCases>
  purchases: PurchaseUseCases
  sales: SaleUseCases
}

/** Composition root: wires infrastructure adapters into application use cases. */
export const createContainer = (http: HttpClient = new HttpClient()): AppDependencies => ({
  getSystemHealth: makeGetSystemHealth(new HttpHealthGateway(http)),
  products: makeProductUseCases(new HttpProductGateway(http)),
  partners: {
    suppliers: makePartnerUseCases(new HttpPartnerGateway(http, 'suppliers')),
    customers: makePartnerUseCases(new HttpPartnerGateway(http, 'customers')),
  },
  purchases: makePurchaseUseCases(new HttpPurchaseGateway(http)),
  sales: makeSaleUseCases(new HttpSaleGateway(http)),
})
