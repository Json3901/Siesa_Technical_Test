import type { SaleGateway } from '../../application/ports/SaleGateway'
import type { NewSale, Sale } from '../../domain/sales/Sale'
import type { HttpClient } from '../http/HttpClient'

/** Adapter over `/api/sales` (HU-08). */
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
}
