import type { SaleGateway } from '../../application/ports/SaleGateway'
import type { NewSale, Sale, SaleFilter, SaleSummary } from '../../domain/sales/Sale'
import type { HttpClient } from '../http/HttpClient'
import { toQueryString } from '../http/query'

/** Adapter over `/api/sales` (HU-08, HU-09, HU-11). */
export class HttpSaleGateway implements SaleGateway {
  private readonly http: HttpClient

  constructor(http: HttpClient) {
    this.http = http
  }

  create(sale: NewSale): Promise<Sale> {
    return this.http.post('/api/sales', sale)
  }

  get(id: number): Promise<Sale> {
    return this.http.get(`/api/sales/${id}`)
  }

  cancel(id: number, reason: string): Promise<Sale> {
    return this.http.post(`/api/sales/${id}/cancel`, { reason })
  }

  list(filter: SaleFilter): Promise<SaleSummary[]> {
    return this.http.get(`/api/sales${toQueryString({ customerId: filter.customerId, status: filter.status })}`)
  }
}
