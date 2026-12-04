import { CAlert, CButton, CCard, CCardBody, CCardHeader, CCol, CForm, CFormSelect, CRow } from '@coreui/react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import type { PurchaseDraft } from '../../../application/use-cases/purchases/purchaseUseCases'
import { newDraftLine, type DraftLine } from '../../../domain/documents/Document'
import type { Purchase } from '../../../domain/purchasing/Purchase'
import { useDependencies } from '../../../di/dependenciesContext'
import { ErrorAlert } from '../../components/ErrorAlert'
import { fieldErrorsOf } from '../../components/fieldErrors'
import { LinesEditor } from '../../components/LinesEditor'
import { formatMoney } from '../../formatting'
import { usePartners } from '../../hooks/usePartners'
import { useProducts } from '../../hooks/useProducts'

/** HU-06: register and confirm a purchase. Stock and average cost are updated by the backend. */
export default function NewPurchasePage() {
  const { purchases } = useDependencies()
  const queryClient = useQueryClient()
  const { data: suppliers = [] } = usePartners('suppliers', { isActive: true })
  const { data: products = [] } = useProducts({ isActive: true })
  const [supplierId, setSupplierId] = useState<number | null>(null)
  const [lines, setLines] = useState<DraftLine[]>(() => [newDraftLine()])
  const [created, setCreated] = useState<Purchase | null>(null)

  const create = useMutation({
    mutationFn: (draft: PurchaseDraft) => purchases.create(draft),
    onSuccess: (purchase) => {
      setCreated(purchase)
      setSupplierId(null)
      setLines([newDraftLine()])
      // Stock and average cost changed: every product view must refresh.
      return queryClient.invalidateQueries({ queryKey: ['products'] })
    },
  })
  const errors = fieldErrorsOf(create.error)

  const submit = (event: FormEvent) => {
    event.preventDefault()
    setCreated(null)
    create.mutate({ supplierId, lines })
  }

  return (
    <CCard className="mb-4">
      <CCardHeader>
        <strong>New purchase</strong>
      </CCardHeader>
      <CCardBody>
        {created && (
          <CAlert color="success" role="status">
            Purchase <strong>{created.number}</strong> confirmed for {formatMoney(created.totalAmount)}. Stock and average costs were updated.{' '}
            <Link to={`/purchases/${created.id}`}>View purchase</Link>
          </CAlert>
        )}
        <ErrorAlert error={create.error} />
        <CForm onSubmit={submit} noValidate>
          <CRow className="mb-3">
            <CCol md={6}>
              <CFormSelect
                id="purchase-supplier"
                label="Supplier"
                value={supplierId ?? ''}
                onChange={(event) => setSupplierId(event.target.value ? Number(event.target.value) : null)}
                invalid={Boolean(errors.SupplierId)}
                feedbackInvalid={errors.SupplierId?.join(' ')}
                options={[
                  { label: 'Select a supplier…', value: '' },
                  ...suppliers.map((supplier) => ({ label: supplier.name, value: String(supplier.id) })),
                ]}
              />
            </CCol>
          </CRow>
          {errors.Lines && (
            <p className="text-danger small" role="alert">
              {errors.Lines.join(' ')}
            </p>
          )}
          <LinesEditor
            lines={lines}
            products={products}
            errors={errors}
            onChange={setLines}
            unitValue={{ label: 'Unit cost', editable: true }}
          />
          <div className="d-flex justify-content-end">
            <CButton color="primary" type="submit" disabled={create.isPending}>
              {create.isPending ? 'Saving…' : 'Confirm purchase'}
            </CButton>
          </div>
        </CForm>
      </CCardBody>
    </CCard>
  )
}
