import type { DocumentStatus } from '../documents/Document'

export interface PurchaseLine {
  productId: number
  sku: string
  productName: string
  quantity: number
  unitCost: number
  lineTotal: number
}

export interface Purchase {
  id: number
  number: string
  supplierId: number
  supplierName: string
  status: DocumentStatus
  totalAmount: number
  createdAt: string
  cancelledAt: string | null
  cancellationReason: string | null
  lines: PurchaseLine[]
}

export interface PurchaseSummary {
  id: number
  number: string
  supplierId: number
  supplierName: string
  status: DocumentStatus
  totalAmount: number
  lineCount: number
  createdAt: string
  cancelledAt: string | null
}

export interface PurchaseFilter {
  supplierId?: number
  status?: DocumentStatus
}

export interface NewPurchase {
  supplierId: number
  lines: { productId: number; quantity: number; unitCost: number }[]
}
