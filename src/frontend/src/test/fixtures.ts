import { HttpResponse, http } from 'msw'
import type { Partner } from '../domain/catalog/Partner'
import type { Product } from '../domain/catalog/Product'
import { server } from './server'

export const makeProduct = (overrides: Partial<Product> = {}): Product => ({
  id: 1,
  sku: 'LAP-1',
  name: 'Laptop',
  salePrice: 1500,
  minStockThreshold: 2,
  isActive: true,
  currentStock: 10,
  averageCost: 1200,
  createdAt: '2026-12-04T10:00:00Z',
  updatedAt: '2026-12-04T10:00:00Z',
  ...overrides,
})

export const makePartner = (overrides: Partial<Partner> = {}): Partner => ({
  id: 1,
  name: 'ACME Corp',
  taxId: null,
  email: null,
  phone: null,
  isActive: true,
  createdAt: '2026-12-04T10:00:00Z',
  updatedAt: '2026-12-04T10:00:00Z',
  ...overrides,
})

/** Serves fixed catalog lists for pages that only read them (document forms). */
export function useCatalogApi({
  products = [makeProduct()],
  suppliers = [makePartner()],
  customers = [makePartner({ name: 'Jane Doe' })],
}: { products?: Product[]; suppliers?: Partner[]; customers?: Partner[] } = {}) {
  server.use(
    http.get('*/api/products', () => HttpResponse.json(products)),
    http.get('*/api/suppliers', () => HttpResponse.json(suppliers)),
    http.get('*/api/customers', () => HttpResponse.json(customers)),
  )
}
