import { CButton, CForm, CFormInput, CModal, CModalBody, CModalFooter, CModalHeader, CModalTitle } from '@coreui/react'
import { useState, type FormEvent } from 'react'
import type { Partner, PartnerInput } from '../../../domain/catalog/Partner'
import { ErrorAlert } from '../../components/ErrorAlert'
import { fieldErrorsOf } from '../../components/fieldErrors'

interface Props {
  singular: string
  partner: Partner | null
  saving: boolean
  error: unknown
  onSubmit: (input: PartnerInput) => void
  onClose: () => void
}

const FIELDS: { key: keyof PartnerInput; error: string; label: string; type?: string }[] = [
  { key: 'name', error: 'Name', label: 'Name' },
  { key: 'taxId', error: 'TaxId', label: 'Tax id' },
  { key: 'email', error: 'Email', label: 'Email', type: 'email' },
  { key: 'phone', error: 'Phone', label: 'Phone' },
]

export function PartnerFormModal({ singular, partner, saving, error, onSubmit, onClose }: Props) {
  const [values, setValues] = useState<PartnerInput>({
    name: partner?.name ?? '',
    taxId: partner?.taxId ?? '',
    email: partner?.email ?? '',
    phone: partner?.phone ?? '',
  })
  const errors = fieldErrorsOf(error)

  const submit = (event: FormEvent) => {
    event.preventDefault()
    onSubmit(values)
  }

  return (
    <CModal visible onClose={onClose} aria-labelledby="partner-form-title">
      <CForm onSubmit={submit} noValidate>
        <CModalHeader>
          <CModalTitle id="partner-form-title">{partner ? `Edit ${singular}` : `New ${singular}`}</CModalTitle>
        </CModalHeader>
        <CModalBody>
          <ErrorAlert error={error} />
          {FIELDS.map((field) => (
            <CFormInput
              key={field.key}
              className="mb-3"
              id={`partner-${field.key}`}
              label={field.label}
              type={field.type ?? 'text'}
              value={values[field.key]}
              onChange={(event) => setValues({ ...values, [field.key]: event.target.value })}
              invalid={Boolean(errors[field.error])}
              feedbackInvalid={errors[field.error]?.join(' ')}
            />
          ))}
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
