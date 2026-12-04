import {
  CButton,
  CForm,
  CFormInput,
  CFormSelect,
  CFormTextarea,
  CModal,
  CModalBody,
  CModalFooter,
  CModalHeader,
  CModalTitle,
} from '@coreui/react'
import { useState, type FormEvent } from 'react'
import type { AdjustmentDraft } from '../../../application/use-cases/inventory/inventoryUseCases'
import type { AdjustmentType, InventoryItem } from '../../../domain/inventory/Inventory'
import { ErrorAlert } from '../../components/ErrorAlert'
import { fieldErrorsOf } from '../../components/fieldErrors'
import { formatCost } from '../../formatting'

interface Props {
  item: InventoryItem
  saving: boolean
  error: unknown
  onSubmit: (draft: AdjustmentDraft) => void
  onClose: () => void
}

/** HU-05: manual entry or exit with a mandatory reason. */
export function AdjustmentModal({ item, saving, error, onSubmit, onClose }: Props) {
  const [draft, setDraft] = useState<AdjustmentDraft>({ productId: item.productId, type: 'In', quantity: '1', unitCost: '', reason: '' })
  const errors = fieldErrorsOf(error)
  const change = (patch: Partial<AdjustmentDraft>) => setDraft({ ...draft, ...patch })

  const submit = (event: FormEvent) => {
    event.preventDefault()
    onSubmit(draft)
  }

  return (
    <CModal visible onClose={onClose} aria-labelledby="adjustment-title">
      <CForm onSubmit={submit} noValidate>
        <CModalHeader>
          <CModalTitle id="adjustment-title">
            Adjust {item.sku} (stock {item.currentStock})
          </CModalTitle>
        </CModalHeader>
        <CModalBody>
          <ErrorAlert error={error} />
          <CFormSelect
            className="mb-3"
            id="adjustment-type"
            label="Type"
            value={draft.type}
            onChange={(event) => change({ type: event.target.value as AdjustmentType })}
            options={[
              { label: 'Entry (adds units)', value: 'In' },
              { label: 'Exit (removes units)', value: 'Out' },
            ]}
          />
          <CFormInput
            className="mb-3"
            id="adjustment-quantity"
            label="Quantity"
            type="number"
            min={1}
            step={1}
            value={draft.quantity}
            onChange={(event) => change({ quantity: event.target.value })}
            invalid={Boolean(errors.Quantity)}
            feedbackInvalid={errors.Quantity?.join(' ')}
          />
          {draft.type === 'In' ? (
            <CFormInput
              className="mb-3"
              id="adjustment-unit-cost"
              label="Unit cost"
              type="number"
              min={0}
              step="0.01"
              value={draft.unitCost}
              onChange={(event) => change({ unitCost: event.target.value })}
              invalid={Boolean(errors.UnitCost)}
              feedbackInvalid={errors.UnitCost?.join(' ')}
            />
          ) : (
            <p className="small text-body-secondary">Exits leave at the current average cost ({formatCost(item.averageCost)}).</p>
          )}
          <CFormTextarea
            id="adjustment-reason"
            label="Reason"
            rows={2}
            value={draft.reason}
            onChange={(event) => change({ reason: event.target.value })}
            invalid={Boolean(errors.Reason)}
            feedbackInvalid={errors.Reason?.join(' ')}
          />
        </CModalBody>
        <CModalFooter>
          <CButton color="secondary" variant="outline" onClick={onClose}>
            Dismiss
          </CButton>
          <CButton color="primary" type="submit" disabled={saving}>
            {saving ? 'Saving…' : 'Record adjustment'}
          </CButton>
        </CModalFooter>
      </CForm>
    </CModal>
  )
}
