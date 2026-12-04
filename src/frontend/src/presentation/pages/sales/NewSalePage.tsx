import { CAlert, CButton, CCard, CCardBody, CCardHeader, CCol, CForm, CFormSelect, CRow } from '@coreui/react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import type { SaleDraft } from '../../../application/use-cases/sales/saleUseCases'
import { newDraftLine, type DraftLine } from '../../../domain/documents/Document'
import type { Sale } from '../../../domain/sales/Sale'
import { useDependencies } from '../../../di/dependenciesContext'
import { ErrorAlert } from '../../components/ErrorAlert'
import { fieldErrorsOf } from '../../components/fieldErrors'
import { LinesEditor } from '../../components/LinesEditor'
import { formatMoney } from '../../formatting'
import { usePartners } from '../../hooks/usePartners'
import { useProducts } from '../../hooks/useProducts'

/**
 * HU-08: register and confirm a sale. Prices come from the catalog and are frozen by the backend (RN-06);
 * the backend rejects the whole sale when any line lacks stock (RN-03, RN-04).
 */
export default function NewSalePage() {
  const { sales } = useDependencies()
  const queryClient = useQueryClient()
  const { data: customers = [] } = usePartners('customers', { isActive: true })
  const { data: products = [] } = useProducts({ isActive: true })
  const [customerId, setCustomerId] = useState<number | null>(null)
  const [lines, setLines] = useState<DraftLine[]>(() => [newDraftLine()])
  const [created, setCreated] = useState<Sale | null>(null)

  const create = useMutation({
    mutationFn: (draft: SaleDraft) => sales.create(draft),
    onSuccess: (sale) => {
      setCreated(sale)
      setCustomerId(null)
      setLines([newDraftLine()])
      return queryClient.invalidateQueries({ queryKey: ['products'] })
    },
    // A 409 means the stock changed meanwhile: refresh it so the user sees the real availability.
    onError: () => queryClient.invalidateQueries({ queryKey: ['products'] }),
  })
  const errors = fieldErrorsOf(create.error)

  const submit = (event: FormEvent) => {
    event.preventDefault()
    setCreated(null)
    create.mutate({ customerId, lines })
  }

  return (
    <CCard className="mb-4">
      <CCardHeader>
        <strong>New sale</strong>
      </CCardHeader>
      <CCardBody>
        {created && (
          <CAlert color="success" role="status">
            Sale <strong>{created.number}</strong> confirmed for {formatMoney(created.totalAmount)}. Stock was updated.{' '}
            <Link to={`/sales/${created.id}`}>View sale</Link>
          </CAlert>
        )}
        <ErrorAlert error={create.error} />
        <CForm onSubmit={submit} noValidate>
          <CRow className="mb-3">
            <CCol md={6}>
              <CFormSelect
                id="sale-customer"
                label="Customer"
                value={customerId ?? ''}
                onChange={(event) => setCustomerId(event.target.value ? Number(event.target.value) : null)}
                invalid={Boolean(errors.CustomerId)}
                feedbackInvalid={errors.CustomerId?.join(' ')}
                options={[
                  { label: 'Select a customer…', value: '' },
                  ...customers.map((customer) => ({ label: customer.name, value: String(customer.id) })),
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
            unitValue={{ label: 'Unit price', editable: false, of: (product) => product?.salePrice ?? 0 }}
          />
          <div className="d-flex justify-content-end">
            <CButton color="primary" type="submit" disabled={create.isPending}>
              {create.isPending ? 'Saving…' : 'Confirm sale'}
            </CButton>
          </div>
        </CForm>
      </CCardBody>
    </CCard>
  )
}
