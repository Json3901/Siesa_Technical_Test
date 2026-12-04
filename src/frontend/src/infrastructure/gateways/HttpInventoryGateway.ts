import type { InventoryGateway } from '../../application/ports/InventoryGateway'
import type { InventoryAdjustment, InventoryFilter, InventoryItem, NewInventoryAdjustment, StockMovement } from '../../domain/inventory/Inventory'
import type { HttpClient } from '../http/HttpClient'
import { toQueryString } from '../http/query'

/** Adapter over `/api/inventory` and the product ledger (HU-03, HU-04, HU-05). */
export class HttpInventoryGateway implements InventoryGateway {
  private readonly http: HttpClient

  constructor(http: HttpClient) {
    this.http = http
  }

  list(filter: InventoryFilter): Promise<InventoryItem[]> {
    return this.http.get(`/api/inventory${toQueryString({ search: filter.search, lowStockOnly: filter.lowStockOnly })}`)
  }

  movements(productId: number): Promise<StockMovement[]> {
    return this.http.get(`/api/products/${productId}/stock-movements`)
  }

  adjust(adjustment: NewInventoryAdjustment): Promise<InventoryAdjustment> {
    return this.http.post('/api/inventory-adjustments', adjustment)
  }
}
