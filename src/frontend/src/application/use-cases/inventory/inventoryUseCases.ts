import type {
  AdjustmentType,
  InventoryAdjustment,
  InventoryFilter,
  InventoryItem,
  StockMovement,
} from '../../../domain/inventory/Inventory'
import type { InventoryGateway } from '../../ports/InventoryGateway'
import { rejectIfInvalid, ValidationErrors, type FieldErrors } from '../../validation'
import { validateCancellation } from '../documents/cancellation'

/** Adjustment being edited; numbers stay as text until submitted. */
export interface AdjustmentDraft {
  productId: number
  type: AdjustmentType
  quantity: string
  unitCost: string
  reason: string
}

const hasAtMostTwoDecimals = (value: string) => /^\d+(\.\d{1,2})?$/.test(value.trim())

/** Mirrors CreateInventoryAdjustmentValidator (HU-05). */
export function validateAdjustment(draft: AdjustmentDraft): FieldErrors {
  const errors = new ValidationErrors()
  errors.positiveInteger('Quantity', Number(draft.quantity), 'Quantity')
  if (draft.type === 'In' && (draft.unitCost.trim() === '' || !hasAtMostTwoDecimals(draft.unitCost))) {
    errors.add('UnitCost', 'Unit cost must be a number ≥ 0 with at most 2 decimals.')
  }
  // Same rule as the reason of a cancellation (required, at most 500 characters).
  for (const message of validateCancellation(draft.reason).Reason ?? []) errors.add('Reason', message)
  return errors.result
}

export interface InventoryUseCases {
  list(filter?: InventoryFilter): Promise<InventoryItem[]>
  movements(productId: number): Promise<StockMovement[]>
  adjust(draft: AdjustmentDraft): Promise<InventoryAdjustment>
}

export const makeInventoryUseCases = (gateway: InventoryGateway): InventoryUseCases => ({
  list: (filter = {}) => gateway.list({ search: filter.search?.trim() || undefined, lowStockOnly: filter.lowStockOnly || undefined }),
  movements: (productId) => gateway.movements(productId),
  adjust: async (draft) => {
    rejectIfInvalid(validateAdjustment(draft))
    return gateway.adjust({
      productId: draft.productId,
      type: draft.type,
      quantity: Number(draft.quantity),
      unitCost: draft.type === 'In' ? Number(draft.unitCost) : null,
      reason: draft.reason.trim(),
    })
  },
})
