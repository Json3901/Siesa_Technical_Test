import type { ProductGateway } from '../../application/ports/ProductGateway'
import type { Product, ProductFilter, ProductInput, ProductUpdate } from '../../domain/catalog/Product'
import type { HttpClient } from '../http/HttpClient'
import { toQueryString } from '../http/query'

/** Adapter over `/api/products` (HU-01). */
export class HttpProductGateway implements ProductGateway {
  private readonly http: HttpClient

  constructor(http: HttpClient) {
    this.http = http
  }

  list(filter: ProductFilter): Promise<Product[]> {
    return this.http.get(`/api/products${toQueryString({ search: filter.search, isActive: filter.isActive })}`)
  }

  get(id: number): Promise<Product> {
    return this.http.get(`/api/products/${id}`)
  }

  create(input: ProductInput): Promise<Product> {
    return this.http.post('/api/products', input)
  }

  update(id: number, input: ProductUpdate): Promise<Product> {
    return this.http.put(`/api/products/${id}`, input)
  }

  setStatus(id: number, isActive: boolean): Promise<void> {
    return this.http.patch(`/api/products/${id}/status`, { isActive })
  }
}
