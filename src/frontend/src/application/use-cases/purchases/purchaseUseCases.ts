import { repeatedProducts, type DraftLine } from '../../../domain/documents/Document'
import type { NewPurchase, Purchase, PurchaseFilter, PurchaseSummary } from '../../../domain/purchasing/Purchase'
import { cancellationReason } from '../documents/cancellation'
import type { PurchaseGateway } from '../../ports/PurchaseGateway'
import { rejectIfInvalid, ValidationErrors, type FieldErrors } from '../../validation'

export interface PurchaseDraft {
  supplierId: number | null
  lines: DraftLine[]
}

const hasAtMostTwoDecimals = (value: string) => /^\d+(\.\d{1,2})?$/.test(value.trim())

/**
 * Mirrors CreatePurchaseValidator (HU-06.2, HU-06.3). Errors use the backend keys (`Lines[0].Quantity`),
 * so client and server errors are shown the same way.
 */
export function validatePurchase(draft: PurchaseDraft): FieldErrors {
  const errors = new ValidationErrors()
  if (draft.supplierId === null) errors.add('SupplierId', 'Supplier is required.')
  if (draft.lines.length === 0) errors.add('Lines', 'The purchase must have at least one line.')

  draft.lines.forEach((line, index) => {
    if (line.productId === null) errors.add(`Lines[${index}].ProductId`, 'Product is required.')
    errors.positiveInteger(`Lines[${index}].Quantity`, Number(line.quantity), 'Quantity')
    if (line.unitCost.trim() === '' || !hasAtMostTwoDecimals(line.unitCost)) {
      errors.add(`Lines[${index}].UnitCost`, 'Unit cost must be a number ≥ 0 with at most 2 decimals.')
    }
  })

  for (const productId of repeatedProducts(draft.lines.map((line) => line.productId))) {
    errors.add('Lines', `Product '${productId}' appears more than once in the purchase.`)
  }
  return errors.result
}

export interface PurchaseUseCases {
  create(draft: PurchaseDraft): Promise<Purchase>
  get(id: number): Promise<Purchase>
  list(filter?: PurchaseFilter): Promise<PurchaseSummary[]>
  cancel(id: number, reason: string): Promise<Purchase>
}

export const makePurchaseUseCases = (gateway: PurchaseGateway): PurchaseUseCases => ({
  create: async (draft) => {
    rejectIfInvalid(validatePurchase(draft))
    const purchase: NewPurchase = {
      supplierId: draft.supplierId as number,
      lines: draft.lines.map((line) => ({
        productId: line.productId as number,
        quantity: Number(line.quantity),
        unitCost: Number(line.unitCost),
      })),
    }
    return gateway.create(purchase)
  },
  get: (id) => gateway.get(id),
  list: (filter = {}) => gateway.list(filter),
  cancel: async (id, reason) => gateway.cancel(id, cancellationReason(reason)),
})
