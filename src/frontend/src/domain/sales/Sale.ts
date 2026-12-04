import type { DocumentStatus } from '../documents/Document'

/** Sale line with the price and cost frozen at confirmation time (RN-06). */
export interface SaleLine {
  productId: number
  sku: string
  productName: string
  quantity: number
  unitPrice: number
  unitCostSnapshot: number
  lineTotal: number
}

export interface Sale {
  id: number
  number: string
  customerId: number
  customerName: string
  status: DocumentStatus
  totalAmount: number
  createdAt: string
  cancelledAt: string | null
  cancellationReason: string | null
  lines: SaleLine[]
}

export interface SaleSummary {
  id: number
  number: string
  customerId: number
  customerName: string
  status: DocumentStatus
  totalAmount: number
  lineCount: number
  createdAt: string
  cancelledAt: string | null
}

export interface SaleFilter {
  customerId?: number
  status?: DocumentStatus
}

/** The client sends only products and quantities: prices come from the catalog. */
export interface NewSale {
  customerId: number
  lines: { productId: number; quantity: number }[]
}
