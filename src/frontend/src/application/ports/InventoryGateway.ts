import type { InventoryFilter, InventoryItem, StockMovement } from '../../domain/inventory/Inventory'

export interface InventoryGateway {
  list(filter: InventoryFilter): Promise<InventoryItem[]>
  movements(productId: number): Promise<StockMovement[]>
}
