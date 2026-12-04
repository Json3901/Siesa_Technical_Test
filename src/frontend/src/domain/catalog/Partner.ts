/** Supplier or customer (HU-02). Both have the same shape. */
export interface Partner {
  id: number
  name: string
  taxId: string | null
  email: string | null
  phone: string | null
  isActive: boolean
  createdAt: string
  updatedAt: string
}

export interface PartnerInput {
  name: string
  taxId: string
  email: string
  phone: string
}

export interface PartnerFilter {
  search?: string
  isActive?: boolean
}

export type PartnerKind = 'suppliers' | 'customers'

export const partnerLabels: Record<PartnerKind, { plural: string; singular: string }> = {
  suppliers: { plural: 'Suppliers', singular: 'supplier' },
  customers: { plural: 'Customers', singular: 'customer' },
}
