import type { ProductGateway } from '../../ports/ProductGateway'
import { ApiError } from '../../errors/ApiError'
import { makeProductUseCases, validateProduct } from './productUseCases'
import type { Product } from '../../../domain/catalog/Product'

const product: Product = {
  id: 1,
  sku: 'AB-1',
  name: 'Laptop',
  salePrice: 10,
  minStockThreshold: 2,
  isActive: true,
  currentStock: 0,
  averageCost: 0,
  createdAt: '2026-12-04T10:00:00Z',
  updatedAt: '2026-12-04T10:00:00Z',
}

const fakeGateway = (): ProductGateway => ({
  list: vi.fn().mockResolvedValue([product]),
  get: vi.fn().mockResolvedValue(product),
  create: vi.fn().mockResolvedValue(product),
  update: vi.fn().mockResolvedValue(product),
  setStatus: vi.fn().mockResolvedValue(undefined),
})

describe('validateProduct', () => {
  it('accepts valid input', () => {
    expect(validateProduct({ sku: 'A', name: 'B', salePrice: 0, minStockThreshold: 0 })).toEqual({})
  })

  it('reports every invalid field', () => {
    const errors = validateProduct({ sku: ' ', name: 'x'.repeat(201), salePrice: -1, minStockThreshold: 1.5 })
    expect(Object.keys(errors).sort()).toEqual(['MinStockThreshold', 'Name', 'SalePrice', 'Sku'])
  })

  it('rejects SKUs that are too long and non numeric prices', () => {
    const errors = validateProduct({ sku: 'S'.repeat(51), name: '', salePrice: Number.NaN, minStockThreshold: -1 })
    expect(errors.Sku).toEqual(['SKU must be 50 characters or fewer.'])
    expect(errors.Name).toEqual(['Name is required.'])
    expect(errors.SalePrice).toHaveLength(1)
  })

  it('skips the SKU when updating', () => {
    expect(validateProduct({ name: 'B', salePrice: 1, minStockThreshold: 1 })).toEqual({})
  })
})

describe('makeProductUseCases', () => {
  it('trims the search text and drops it when blank', async () => {
    const gateway = fakeGateway()
    const useCases = makeProductUseCases(gateway)

    await useCases.list({ search: '  lap ', isActive: true })
    await useCases.list({ search: '   ' })
    await useCases.list()

    expect(gateway.list).toHaveBeenNthCalledWith(1, { search: 'lap', isActive: true })
    expect(gateway.list).toHaveBeenNthCalledWith(2, { search: undefined })
    expect(gateway.list).toHaveBeenNthCalledWith(3, { search: undefined })
  })

  it('normalizes the SKU and trims the name on create', async () => {
    const gateway = fakeGateway()
    await makeProductUseCases(gateway).create({ sku: ' ab-1 ', name: ' Laptop ', salePrice: 1, minStockThreshold: 0 })
    expect(gateway.create).toHaveBeenCalledWith({ sku: 'AB-1', name: 'Laptop', salePrice: 1, minStockThreshold: 0 })
  })

  it('rejects invalid input without calling the backend', async () => {
    const gateway = fakeGateway()
    const useCases = makeProductUseCases(gateway)

    await expect(useCases.create({ sku: '', name: '', salePrice: 0, minStockThreshold: 0 })).rejects.toBeInstanceOf(ApiError)
    await expect(useCases.update(1, { name: '', salePrice: 0, minStockThreshold: 0 })).rejects.toMatchObject({
      status: 400,
      fieldErrors: { Name: ['Name is required.'] },
    })
    expect(gateway.create).not.toHaveBeenCalled()
    expect(gateway.update).not.toHaveBeenCalled()
  })

  it('delegates get, update and status changes', async () => {
    const gateway = fakeGateway()
    const useCases = makeProductUseCases(gateway)

    await useCases.get(1)
    await useCases.update(1, { name: ' New ', salePrice: 2, minStockThreshold: 3 })
    await useCases.setStatus(1, false)

    expect(gateway.get).toHaveBeenCalledWith(1)
    expect(gateway.update).toHaveBeenCalledWith(1, { name: 'New', salePrice: 2, minStockThreshold: 3 })
    expect(gateway.setStatus).toHaveBeenCalledWith(1, false)
  })
})
