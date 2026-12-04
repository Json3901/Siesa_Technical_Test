import type { NewPurchase, Purchase } from '../../domain/purchasing/Purchase'

export interface PurchaseGateway {
  create(purchase: NewPurchase): Promise<Purchase>
  get(id: number): Promise<Purchase>
}
