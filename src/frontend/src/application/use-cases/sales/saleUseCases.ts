import { repeatedProducts, type DraftLine } from '../../../domain/documents/Document'
import type { NewSale, Sale, SaleFilter, SaleSummary } from '../../../domain/sales/Sale'
import { cancellationReason } from '../documents/cancellation'
import type { SaleGateway } from '../../ports/SaleGateway'
import { rejectIfInvalid, ValidationErrors, type FieldErrors } from '../../validation'

export interface SaleDraft {
  customerId: number | null
  lines: DraftLine[]
}

/** Mirrors CreateSaleValidator (HU-08.4). Stock is checked by the backend under lock (RN-03, RN-08). */
export function validateSale(draft: SaleDraft): FieldErrors {
  const errors = new ValidationErrors()
  if (draft.customerId === null) errors.add('CustomerId', 'Customer is required.')
  if (draft.lines.length === 0) errors.add('Lines', 'The sale must have at least one line.')

  draft.lines.forEach((line, index) => {
    if (line.productId === null) errors.add(`Lines[${index}].ProductId`, 'Product is required.')
    errors.positiveInteger(`Lines[${index}].Quantity`, Number(line.quantity), 'Quantity')
  })

  for (const productId of repeatedProducts(draft.lines.map((line) => line.productId))) {
    errors.add('Lines', `Product '${productId}' appears more than once in the sale.`)
  }
  return errors.result
}

export interface SaleUseCases {
  create(draft: SaleDraft): Promise<Sale>
  get(id: number): Promise<Sale>
  list(filter?: SaleFilter): Promise<SaleSummary[]>
  cancel(id: number, reason: string): Promise<Sale>
}

export const makeSaleUseCases = (gateway: SaleGateway): SaleUseCases => ({
  create: async (draft) => {
    rejectIfInvalid(validateSale(draft))
    const sale: NewSale = {
      customerId: draft.customerId as number,
      lines: draft.lines.map((line) => ({ productId: line.productId as number, quantity: Number(line.quantity) })),
    }
    return gateway.create(sale)
  },
  get: (id) => gateway.get(id),
  list: (filter = {}) => gateway.list(filter),
  cancel: async (id, reason) => gateway.cancel(id, cancellationReason(reason)),
})
