import { documentTotal, lineTotal, repeatedProducts, roundAmount } from '../../../domain/documents/Document'
import type { PurchaseGateway } from '../../ports/PurchaseGateway'
import { makePurchaseUseCases, validatePurchase, type PurchaseDraft } from './purchaseUseCases'

const line = (productId: number | null, quantity = '1', unitCost = '10') => ({ key: Math.random(), productId, quantity, unitCost })

describe('validatePurchase', () => {
  it('accepts a complete purchase', () => {
    expect(validatePurchase({ supplierId: 1, lines: [line(1, '2', '10.5'), line(2, '1', '0')] })).toEqual({})
  })

  it('requires a supplier and at least one line', () => {
    expect(validatePurchase({ supplierId: null, lines: [] })).toEqual({
      SupplierId: ['Supplier is required.'],
      Lines: ['The purchase must have at least one line.'],
    })
  })

  it('points to the invalid field of each line (HU-06.2)', () => {
    const errors = validatePurchase({ supplierId: 1, lines: [line(null, '0', '-1'), line(2, '1.5', '1.234'), line(3, '1', '')] })
    expect(Object.keys(errors).sort()).toEqual([
      'Lines[0].ProductId',
      'Lines[0].Quantity',
      'Lines[0].UnitCost',
      'Lines[1].Quantity',
      'Lines[1].UnitCost',
      'Lines[2].UnitCost',
    ])
  })

  it('rejects a product repeated in several lines (HU-06.3)', () => {
    expect(validatePurchase({ supplierId: 1, lines: [line(7), line(7), line(null)] }).Lines).toEqual([
      "Product '7' appears more than once in the purchase.",
    ])
  })
})

describe('makePurchaseUseCases', () => {
  const gateway = (): PurchaseGateway => ({ create: vi.fn().mockResolvedValue({ id: 1 }), get: vi.fn().mockResolvedValue({ id: 1 }), list: vi.fn().mockResolvedValue([]), cancel: vi.fn().mockResolvedValue({ id: 1 }) })

  it('converts the draft into numbers before sending it', async () => {
    const fake = gateway()
    const draft: PurchaseDraft = { supplierId: 3, lines: [line(1, '10', '140.00')] }

    await makePurchaseUseCases(fake).create(draft)
    await makePurchaseUseCases(fake).get(1)

    expect(fake.create).toHaveBeenCalledWith({ supplierId: 3, lines: [{ productId: 1, quantity: 10, unitCost: 140 }] })
    expect(fake.get).toHaveBeenCalledWith(1)
    await makePurchaseUseCases(fake).list()
    await makePurchaseUseCases(fake).list({ supplierId: 2, status: 'Cancelled' })
    expect(fake.list).toHaveBeenNthCalledWith(1, {})
    expect(fake.list).toHaveBeenNthCalledWith(2, { supplierId: 2, status: 'Cancelled' })
    await makePurchaseUseCases(fake).cancel(4, 'Wrong supplier')
    expect(fake.cancel).toHaveBeenCalledWith(4, 'Wrong supplier')
  })

  it('does not call the backend when the draft is invalid', async () => {
    const fake = gateway()
    await expect(makePurchaseUseCases(fake).create({ supplierId: null, lines: [] })).rejects.toMatchObject({ status: 400 })
    expect(fake.create).not.toHaveBeenCalled()
  })
})

describe('document math', () => {
  it('rounds half away from zero to 2 decimals', () => {
    expect(roundAmount(1.005)).toBe(1.01)
    expect(roundAmount(-1.005)).toBe(-1.01)
    expect(lineTotal(3, 0.335)).toBe(1.01)
    expect(lineTotal(Number.NaN, 1)).toBe(0)
    expect(documentTotal([{ quantity: 10, unitValue: 140 }, { quantity: 3, unitValue: 0.335 }])).toBe(1401.01)
  })

  it('finds repeated products ignoring empty lines', () => {
    expect(repeatedProducts([1, 2, 1, null, null, 2, 3])).toEqual([1, 2])
  })
})
