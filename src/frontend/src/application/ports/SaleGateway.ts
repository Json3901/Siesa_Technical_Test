import type { NewSale, Sale } from '../../domain/sales/Sale'

export interface SaleGateway {
  create(sale: NewSale): Promise<Sale>
  get(id: number): Promise<Sale>
}
