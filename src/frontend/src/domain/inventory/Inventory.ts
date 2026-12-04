/** Row of the inventory panel (HU-03). Value and low-stock flag are computed by the backend. */
export interface InventoryItem {
  productId: number
  sku: string
  name: string
  isActive: boolean
  currentStock: number
  averageCost: number
  inventoryValue: number
  minStockThreshold: number
  lowStock: boolean
}

export interface InventoryFilter {
  search?: string
  lowStockOnly?: boolean
}

/** Closed set of Stock Ledger movement types (RN-11). */
export type StockMovementType = 'PurchaseIn' | 'PurchaseCancelOut' | 'SaleOut' | 'SaleCancelIn' | 'AdjustmentIn' | 'AdjustmentOut'

export type StockReferenceType = 'Purchase' | 'Sale' | 'InventoryAdjustment'

/** Immutable Stock Ledger entry (HU-04). */
export interface StockMovement {
  id: number
  movementType: StockMovementType
  quantity: number
  unitCost: number
  balanceAfter: number
  averageCostAfter: number
  referenceType: StockReferenceType
  referenceId: number
  referenceNumber: string
  createdAt: string
}

export type AdjustmentType = 'In' | 'Out'

/** Manual adjustment as sent to the API (HU-05). Exits carry no cost: they use the average (RN-12). */
export interface NewInventoryAdjustment {
  productId: number
  type: AdjustmentType
  quantity: number
  unitCost: number | null
  reason: string
}

export interface InventoryAdjustment {
  id: number
  number: string
  productId: number
  sku: string
  type: AdjustmentType
  quantity: number
  unitCost: number
  reason: string
  balanceAfter: number
  averageCostAfter: number
  createdAt: string
}

const inboundTypes: ReadonlySet<StockMovementType> = new Set(['PurchaseIn', 'SaleCancelIn', 'AdjustmentIn'])

/** Movements that add units to stock. */
export const isInbound = (type: StockMovementType): boolean => inboundTypes.has(type)

/** Quantity with its sign, as an accountant reads the ledger (+10, -3). */
export const signedQuantity = (movement: Pick<StockMovement, 'movementType' | 'quantity'>): string =>
  `${isInbound(movement.movementType) ? '+' : '-'}${movement.quantity}`

/** Screen of the source document, when there is one (adjustments have no detail page). */
export const referencePath = (movement: Pick<StockMovement, 'referenceType' | 'referenceId'>): string | null => {
  if (movement.referenceType === 'Purchase') return `/purchases/${movement.referenceId}`
  if (movement.referenceType === 'Sale') return `/sales/${movement.referenceId}`
  return null
}

/** Sum of the value of every listed product. */
export const totalInventoryValue = (items: Pick<InventoryItem, 'inventoryValue'>[]): number =>
  Math.round(items.reduce((total, item) => total + item.inventoryValue, 0) * 100) / 100
