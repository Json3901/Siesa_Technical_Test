import { CButton, CForm, CFormInput, CModal, CModalBody, CModalFooter, CModalHeader, CModalTitle } from '@coreui/react'
import { useState, type FormEvent } from 'react'
import type { Product, ProductInput } from '../../../domain/catalog/Product'
import { ErrorAlert } from '../../components/ErrorAlert'
import { fieldErrorsOf } from '../../components/fieldErrors'

interface Props {
  /** Product being edited, or null to create a new one. */
  product: Product | null
  saving: boolean
  error: unknown
  onSubmit: (input: ProductInput) => void
  onClose: () => void
}

export function ProductFormModal({ product, saving, error, onSubmit, onClose }: Props) {
  const [sku, setSku] = useState(product?.sku ?? '')
  const [name, setName] = useState(product?.name ?? '')
  const [salePrice, setSalePrice] = useState(String(product?.salePrice ?? 0))
  const [minStockThreshold, setMinStockThreshold] = useState(String(product?.minStockThreshold ?? 0))
  const errors = fieldErrorsOf(error)

  const submit = (event: FormEvent) => {
    event.preventDefault()
    onSubmit({ sku, name, salePrice: Number(salePrice), minStockThreshold: Number(minStockThreshold) })
  }

  return (
    <CModal visible onClose={onClose} aria-labelledby="product-form-title">
      <CForm onSubmit={submit} noValidate>
        <CModalHeader>
          <CModalTitle id="product-form-title">{product ? `Edit product ${product.sku}` : 'New product'}</CModalTitle>
        </CModalHeader>
        <CModalBody>
          <ErrorAlert error={error} />
          <CFormInput
            className="mb-3"
            id="product-sku"
            label="SKU"
            value={sku}
            disabled={product !== null}
            text={product ? 'The SKU cannot be changed.' : 'Stored in upper case; must be unique.'}
            onChange={(event) => setSku(event.target.value)}
            invalid={Boolean(errors.Sku)}
            feedbackInvalid={errors.Sku?.join(' ')}
          />
          <CFormInput
            className="mb-3"
            id="product-name"
            label="Name"
            value={name}
            onChange={(event) => setName(event.target.value)}
            invalid={Boolean(errors.Name)}
            feedbackInvalid={errors.Name?.join(' ')}
          />
          <CFormInput
            className="mb-3"
            id="product-price"
            label="Sale price"
            type="number"
            min={0}
            step="0.01"
            value={salePrice}
            onChange={(event) => setSalePrice(event.target.value)}
            invalid={Boolean(errors.SalePrice)}
            feedbackInvalid={errors.SalePrice?.join(' ')}
          />
          <CFormInput
            id="product-threshold"
            label="Minimum stock"
            type="number"
            min={0}
            step="1"
            value={minStockThreshold}
            onChange={(event) => setMinStockThreshold(event.target.value)}
            invalid={Boolean(errors.MinStockThreshold)}
            feedbackInvalid={errors.MinStockThreshold?.join(' ')}
          />
        </CModalBody>
        <CModalFooter>
          <CButton color="secondary" variant="outline" onClick={onClose}>
            Cancel
          </CButton>
          <CButton color="primary" type="submit" disabled={saving}>
            {saving ? 'Saving…' : 'Save'}
          </CButton>
        </CModalFooter>
      </CForm>
    </CModal>
  )
}
