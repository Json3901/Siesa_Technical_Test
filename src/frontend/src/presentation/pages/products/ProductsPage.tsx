import {
  CBadge,
  CButton,
  CCard,
  CCardBody,
  CCardHeader,
  CCol,
  CFormInput,
  CRow,
  CSpinner,
  CTable,
  CTableBody,
  CTableDataCell,
  CTableHead,
  CTableHeaderCell,
  CTableRow,
} from '@coreui/react'
import { useState } from 'react'
import { isLowStock, type Product, type ProductInput } from '../../../domain/catalog/Product'
import { ErrorAlert } from '../../components/ErrorAlert'
import { StatusFilter } from '../../components/StatusFilter'
import { toIsActive, type StatusFilterValue } from '../../components/statusFilterValue'
import { formatCost, formatMoney } from '../../formatting'
import { useProductMutations, useProducts } from '../../hooks/useProducts'
import { ProductFormModal } from './ProductFormModal'

type Editing = { product: Product | null } | null

/** HU-01: list, search, create, edit and activate/deactivate products. */
export default function ProductsPage() {
  const [search, setSearch] = useState('')
  const [status, setStatus] = useState<StatusFilterValue>('all')
  const [editing, setEditing] = useState<Editing>(null)
  const { data: products, isPending, error } = useProducts({ search, isActive: toIsActive(status) })
  const { create, update, setStatus: changeStatus } = useProductMutations()

  const saving = create.isPending || update.isPending
  const formError = editing?.product ? update.error : create.error

  const openForm = (product: Product | null) => {
    create.reset()
    update.reset()
    setEditing({ product })
  }

  const save = (input: ProductInput) => {
    const options = { onSuccess: () => setEditing(null) }
    if (editing?.product) {
      update.mutate({ id: editing.product.id, input }, options)
    } else {
      create.mutate(input, options)
    }
  }

  return (
    <CCard className="mb-4">
      <CCardHeader className="d-flex justify-content-between align-items-center">
        <strong>Products</strong>
        <CButton color="primary" size="sm" onClick={() => openForm(null)}>
          New product
        </CButton>
      </CCardHeader>
      <CCardBody>
        <CRow className="g-2 mb-3">
          <CCol md={8}>
            <CFormInput
              aria-label="Search products"
              placeholder="Search by SKU or name"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
            />
          </CCol>
          <CCol md={4}>
            <StatusFilter value={status} onChange={setStatus} />
          </CCol>
        </CRow>

        <ErrorAlert error={error ?? changeStatus.error} />
        {isPending && <CSpinner size="sm" role="status" aria-label="Loading products" />}

        {products && products.length === 0 && <p className="text-body-secondary mb-0">No products found.</p>}
        {products && products.length > 0 && (
          <CTable hover responsive align="middle" small>
            <CTableHead>
              <CTableRow>
                <CTableHeaderCell>SKU</CTableHeaderCell>
                <CTableHeaderCell>Name</CTableHeaderCell>
                <CTableHeaderCell className="text-end">Sale price</CTableHeaderCell>
                <CTableHeaderCell className="text-end">Stock</CTableHeaderCell>
                <CTableHeaderCell className="text-end">Average cost</CTableHeaderCell>
                <CTableHeaderCell>Status</CTableHeaderCell>
                <CTableHeaderCell className="text-end">Actions</CTableHeaderCell>
              </CTableRow>
            </CTableHead>
            <CTableBody>
              {products.map((product) => (
                <CTableRow key={product.id}>
                  <CTableDataCell className="font-monospace">{product.sku}</CTableDataCell>
                  <CTableDataCell>{product.name}</CTableDataCell>
                  <CTableDataCell className="text-end">{formatMoney(product.salePrice)}</CTableDataCell>
                  <CTableDataCell className="text-end">
                    <CBadge color={isLowStock(product) ? 'danger' : 'success'} title={`Minimum: ${product.minStockThreshold}`}>
                      {product.currentStock}
                    </CBadge>
                  </CTableDataCell>
                  <CTableDataCell className="text-end">{formatCost(product.averageCost)}</CTableDataCell>
                  <CTableDataCell>
                    <CBadge color={product.isActive ? 'success' : 'secondary'}>{product.isActive ? 'Active' : 'Inactive'}</CBadge>
                  </CTableDataCell>
                  <CTableDataCell className="text-end text-nowrap">
                    <CButton color="link" size="sm" onClick={() => openForm(product)} aria-label={`Edit ${product.sku}`}>
                      Edit
                    </CButton>
                    <CButton
                      color="link"
                      size="sm"
                      disabled={changeStatus.isPending}
                      onClick={() => changeStatus.mutate({ id: product.id, isActive: !product.isActive })}
                      aria-label={`${product.isActive ? 'Deactivate' : 'Activate'} ${product.sku}`}
                    >
                      {product.isActive ? 'Deactivate' : 'Activate'}
                    </CButton>
                  </CTableDataCell>
                </CTableRow>
              ))}
            </CTableBody>
          </CTable>
        )}
      </CCardBody>

      {editing && (
        <ProductFormModal
          product={editing.product}
          saving={saving}
          error={formError}
          onSubmit={save}
          onClose={() => setEditing(null)}
        />
      )}
    </CCard>
  )
}
