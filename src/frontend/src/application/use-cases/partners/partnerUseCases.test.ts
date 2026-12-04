import type { Partner } from '../../../domain/catalog/Partner'
import type { PartnerGateway } from '../../ports/PartnerGateway'
import { makePartnerUseCases, validatePartner } from './partnerUseCases'

const partner: Partner = {
  id: 1,
  name: 'ACME',
  taxId: null,
  email: null,
  phone: null,
  isActive: true,
  createdAt: '2026-12-04T10:00:00Z',
  updatedAt: '2026-12-04T10:00:00Z',
}

const fakeGateway = (): PartnerGateway => ({
  list: vi.fn().mockResolvedValue([partner]),
  get: vi.fn().mockResolvedValue(partner),
  create: vi.fn().mockResolvedValue(partner),
  update: vi.fn().mockResolvedValue(partner),
  setStatus: vi.fn().mockResolvedValue(undefined),
})

const blank = { name: '', taxId: '', email: '', phone: '' }

describe('validatePartner', () => {
  it('requires a name and accepts empty optional fields', () => {
    expect(validatePartner(blank)).toEqual({ Name: ['Name is required.'] })
    expect(validatePartner({ ...blank, name: 'ACME' })).toEqual({})
  })

  it('checks the email format and the lengths', () => {
    const errors = validatePartner({ name: 'x'.repeat(201), taxId: 't'.repeat(31), email: 'nope', phone: 'p'.repeat(31) })
    expect(Object.keys(errors).sort()).toEqual(['Email', 'Name', 'Phone', 'TaxId'])
    expect(validatePartner({ ...blank, name: 'A', email: ' a@b.co ' })).toEqual({})
  })
})

describe('makePartnerUseCases', () => {
  it('trims inputs and search text', async () => {
    const gateway = fakeGateway()
    const useCases = makePartnerUseCases(gateway)

    await useCases.list({ search: ' acme ', isActive: true })
    await useCases.list()
    await useCases.create({ name: ' ACME ', taxId: ' 1 ', email: '', phone: ' 2 ' })
    await useCases.update(1, { name: ' B ', taxId: '', email: ' b@c.co ', phone: '' })
    await useCases.get(1)
    await useCases.setStatus(1, false)

    expect(gateway.list).toHaveBeenNthCalledWith(1, { search: 'acme', isActive: true })
    expect(gateway.list).toHaveBeenNthCalledWith(2, { search: undefined })
    expect(gateway.create).toHaveBeenCalledWith({ name: 'ACME', taxId: '1', email: '', phone: '2' })
    expect(gateway.update).toHaveBeenCalledWith(1, { name: 'B', taxId: '', email: 'b@c.co', phone: '' })
    expect(gateway.get).toHaveBeenCalledWith(1)
    expect(gateway.setStatus).toHaveBeenCalledWith(1, false)
  })

  it('rejects invalid input before calling the backend', async () => {
    const gateway = fakeGateway()
    const useCases = makePartnerUseCases(gateway)

    await expect(useCases.create(blank)).rejects.toMatchObject({ status: 400 })
    await expect(useCases.update(1, blank)).rejects.toMatchObject({ status: 400 })
    expect(gateway.create).not.toHaveBeenCalled()
    expect(gateway.update).not.toHaveBeenCalled()
  })
})
