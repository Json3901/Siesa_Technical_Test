import type { PurchaseGateway } from '../../application/ports/PurchaseGateway'
import type { NewPurchase, Purchase, PurchaseFilter, PurchaseSummary } from '../../domain/purchasing/Purchase'
import type { HttpClient } from '../http/HttpClient'
import { toQueryString } from '../http/query'

/** Adapter over `/api/purchases` (HU-06, HU-07, HU-10). */
export class HttpPurchaseGateway implements PurchaseGateway {
  private readonly http: HttpClient

  constructor(http: HttpClient) {
    this.http = http
  }

  create(purchase: NewPurchase): Promise<Purchase> {
    return this.http.post('/api/purchases', purchase)
  }

  get(id: number): Promise<Purchase> {
    return this.http.get(`/api/purchases/${id}`)
  }

  cancel(id: number, reason: string): Promise<Purchase> {
    return this.http.post(`/api/purchases/${id}/cancel`, { reason })
  }

  list(filter: PurchaseFilter): Promise<PurchaseSummary[]> {
    return this.http.get(`/api/purchases${toQueryString({ supplierId: filter.supplierId, status: filter.status })}`)
  }
}
