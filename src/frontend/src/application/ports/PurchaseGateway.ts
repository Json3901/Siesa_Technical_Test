import type { NewPurchase, Purchase, PurchaseFilter, PurchaseSummary } from '../../domain/purchasing/Purchase'

export interface PurchaseGateway {
  create(purchase: NewPurchase): Promise<Purchase>
  get(id: number): Promise<Purchase>
  list(filter: PurchaseFilter): Promise<PurchaseSummary[]>
  cancel(id: number, reason: string): Promise<Purchase>
}
