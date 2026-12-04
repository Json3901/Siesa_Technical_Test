import type { InventoryFilter, InventoryItem, StockMovement } from '../../../domain/inventory/Inventory'
import type { InventoryGateway } from '../../ports/InventoryGateway'

export interface InventoryUseCases {
  list(filter?: InventoryFilter): Promise<InventoryItem[]>
  movements(productId: number): Promise<StockMovement[]>
}

export const makeInventoryUseCases = (gateway: InventoryGateway): InventoryUseCases => ({
  list: (filter = {}) => gateway.list({ search: filter.search?.trim() || undefined, lowStockOnly: filter.lowStockOnly || undefined }),
  movements: (productId) => gateway.movements(productId),
})
