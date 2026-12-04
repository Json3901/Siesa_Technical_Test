import type { Partner, PartnerFilter, PartnerInput } from '../../../domain/catalog/Partner'
import type { PartnerGateway } from '../../ports/PartnerGateway'
import { rejectIfInvalid, ValidationErrors, type FieldErrors } from '../../validation'

const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+$/

/** Client-side mirror of the backend PartnerInputValidator. */
export function validatePartner(input: PartnerInput): FieldErrors {
  const errors = new ValidationErrors()
    .require('Name', input.name, 'Name')
    .maxLength('Name', input.name, 200, 'Name')
    .maxLength('TaxId', input.taxId, 30, 'Tax id')
    .maxLength('Email', input.email, 150, 'Email')
    .maxLength('Phone', input.phone, 30, 'Phone')
  if (input.email.trim() !== '' && !EMAIL_PATTERN.test(input.email.trim())) {
    errors.add('Email', 'Email is not valid.')
  }
  return errors.result
}

const clean = (input: PartnerInput): PartnerInput => ({
  name: input.name.trim(),
  taxId: input.taxId.trim(),
  email: input.email.trim(),
  phone: input.phone.trim(),
})

export interface PartnerUseCases {
  list(filter?: PartnerFilter): Promise<Partner[]>
  get(id: number): Promise<Partner>
  create(input: PartnerInput): Promise<Partner>
  update(id: number, input: PartnerInput): Promise<Partner>
  setStatus(id: number, isActive: boolean): Promise<void>
}

export const makePartnerUseCases = (gateway: PartnerGateway): PartnerUseCases => ({
  list: (filter = {}) => gateway.list({ ...filter, search: filter.search?.trim() || undefined }),
  get: (id) => gateway.get(id),
  create: async (input) => {
    rejectIfInvalid(validatePartner(input))
    return gateway.create(clean(input))
  },
  update: async (id, input) => {
    rejectIfInvalid(validatePartner(input))
    return gateway.update(id, clean(input))
  },
  setStatus: (id, isActive) => gateway.setStatus(id, isActive),
})
