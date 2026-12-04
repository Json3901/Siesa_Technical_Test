import type { SaleGateway } from '../../ports/SaleGateway'
import { makeSaleUseCases, validateSale } from './saleUseCases'

const line = (productId: number | null, quantity = '1') => ({ key: Math.random(), productId, quantity, unitCost: '' })

describe('validateSale', () => {
  it('accepts a complete sale without asking for prices', () => {
    expect(validateSale({ customerId: 1, lines: [line(1, '3'), line(2)] })).toEqual({})
  })

  it('requires a customer, lines, products and positive integer quantities (HU-08.4)', () => {
    expect(validateSale({ customerId: null, lines: [] })).toEqual({
      CustomerId: ['Customer is required.'],
      Lines: ['The sale must have at least one line.'],
    })
    expect(Object.keys(validateSale({ customerId: 1, lines: [line(null, '0'), line(2, '1.5')] })).sort()).toEqual([
      'Lines[0].ProductId',
      'Lines[0].Quantity',
      'Lines[1].Quantity',
    ])
  })

  it('rejects a product repeated in several lines', () => {
    expect(validateSale({ customerId: 1, lines: [line(7), line(7)] }).Lines).toEqual(["Product '7' appears more than once in the sale."])
  })
})

describe('makeSaleUseCases', () => {
  const gateway = (): SaleGateway => ({ create: vi.fn().mockResolvedValue({ id: 1 }), get: vi.fn().mockResolvedValue({ id: 1 }), list: vi.fn().mockResolvedValue([]), cancel: vi.fn().mockResolvedValue({ id: 1 }) })

  it('sends only products and quantities', async () => {
    const fake = gateway()
    await makeSaleUseCases(fake).create({ customerId: 3, lines: [line(1, '2')] })
    await makeSaleUseCases(fake).get(1)

    expect(fake.create).toHaveBeenCalledWith({ customerId: 3, lines: [{ productId: 1, quantity: 2 }] })
    expect(fake.get).toHaveBeenCalledWith(1)
    await makeSaleUseCases(fake).list()
    expect(fake.list).toHaveBeenCalledWith({})
    await makeSaleUseCases(fake).cancel(1, '  Returned ')
    expect(fake.cancel).toHaveBeenCalledWith(1, 'Returned')
    await expect(makeSaleUseCases(fake).cancel(1, ' ')).rejects.toMatchObject({ status: 400 })
    expect(fake.cancel).toHaveBeenCalledTimes(1)
  })

  it('does not call the backend when the draft is invalid', async () => {
    const fake = gateway()
    await expect(makeSaleUseCases(fake).create({ customerId: null, lines: [] })).rejects.toMatchObject({ status: 400 })
    expect(fake.create).not.toHaveBeenCalled()
  })
})
