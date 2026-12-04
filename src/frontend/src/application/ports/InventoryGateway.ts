import type { InventoryAdjustment, InventoryFilter, InventoryItem, NewInventoryAdjustment, StockMovement } from '../../domain/inventory/Inventory'

export interface InventoryGateway {
  list(filter: InventoryFilter): Promise<InventoryItem[]>
  movements(productId: number): Promise<StockMovement[]>
  adjust(adjustment: NewInventoryAdjustment): Promise<InventoryAdjustment>
}
