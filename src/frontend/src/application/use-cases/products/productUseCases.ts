import { normalizeSku, type Product, type ProductFilter, type ProductInput, type ProductUpdate } from '../../../domain/catalog/Product'
import type { ProductGateway } from '../../ports/ProductGateway'
import { rejectIfInvalid, ValidationErrors, type FieldErrors } from '../../validation'

export const SKU_MAX_LENGTH = 50
export const NAME_MAX_LENGTH = 200

/** Client-side mirror of the backend validators, so the user gets feedback before the request. */
export function validateProduct(input: ProductUpdate & { sku?: string }): FieldErrors {
  const errors = new ValidationErrors()
  if (input.sku !== undefined) {
    errors.require('Sku', input.sku, 'SKU').maxLength('Sku', input.sku, SKU_MAX_LENGTH, 'SKU')
  }
  return errors
    .require('Name', input.name, 'Name')
    .maxLength('Name', input.name, NAME_MAX_LENGTH, 'Name')
    .nonNegative('SalePrice', input.salePrice, 'Sale price')
    .nonNegativeInteger('MinStockThreshold', input.minStockThreshold, 'Minimum stock').result
}

export interface ProductUseCases {
  list(filter?: ProductFilter): Promise<Product[]>
  get(id: number): Promise<Product>
  create(input: ProductInput): Promise<Product>
  update(id: number, input: ProductUpdate): Promise<Product>
  setStatus(id: number, isActive: boolean): Promise<void>
}

export const makeProductUseCases = (gateway: ProductGateway): ProductUseCases => ({
  list: (filter = {}) => gateway.list({ ...filter, search: filter.search?.trim() || undefined }),
  get: (id) => gateway.get(id),
  create: async (input) => {
    rejectIfInvalid(validateProduct(input))
    return gateway.create({ ...input, sku: normalizeSku(input.sku), name: input.name.trim() })
  },
  update: async (id, input) => {
    rejectIfInvalid(validateProduct(input))
    return gateway.update(id, { ...input, name: input.name.trim() })
  },
  setStatus: (id, isActive) => gateway.setStatus(id, isActive),
})
