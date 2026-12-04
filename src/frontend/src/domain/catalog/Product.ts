/** Catalog product with its read-only stock balance (owned by the Inventory module). */
export interface Product {
  id: number
  sku: string
  name: string
  salePrice: number
  minStockThreshold: number
  isActive: boolean
  currentStock: number
  averageCost: number
  createdAt: string
  updatedAt: string
}

/** Fields the user can enter. The SKU is immutable after creation (DECISIONS.md). */
export interface ProductInput {
  sku: string
  name: string
  salePrice: number
  minStockThreshold: number
}

export type ProductUpdate = Omit<ProductInput, 'sku'>

export interface ProductFilter {
  search?: string
  isActive?: boolean
}

/** RN-01: SKUs are unique ignoring case and surrounding spaces. */
export const normalizeSku = (sku: string): string => sku.trim().toUpperCase()

export const isLowStock = (product: Pick<Product, 'currentStock' | 'minStockThreshold'>): boolean =>
  product.currentStock <= product.minStockThreshold
