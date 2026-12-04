import type { NewSale, Sale, SaleFilter, SaleSummary } from '../../domain/sales/Sale'

export interface SaleGateway {
  create(sale: NewSale): Promise<Sale>
  get(id: number): Promise<Sale>
  list(filter: SaleFilter): Promise<SaleSummary[]>
  cancel(id: number, reason: string): Promise<Sale>
}
