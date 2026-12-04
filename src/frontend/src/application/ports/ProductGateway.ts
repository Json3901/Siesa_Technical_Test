import type { Product, ProductFilter, ProductInput, ProductUpdate } from '../../domain/catalog/Product'

/** Port: what the application needs from the products backend. */
export interface ProductGateway {
  list(filter: ProductFilter): Promise<Product[]>
  get(id: number): Promise<Product>
  create(input: ProductInput): Promise<Product>
  update(id: number, input: ProductUpdate): Promise<Product>
  setStatus(id: number, isActive: boolean): Promise<void>
}
