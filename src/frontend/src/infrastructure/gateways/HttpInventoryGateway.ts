import type { InventoryGateway } from '../../application/ports/InventoryGateway'
import type { InventoryFilter, InventoryItem, StockMovement } from '../../domain/inventory/Inventory'
import type { HttpClient } from '../http/HttpClient'
import { toQueryString } from '../http/query'

/** Adapter over `/api/inventory` and the product ledger (HU-03, HU-04). */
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
}
