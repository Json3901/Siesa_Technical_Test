import { CButton, CForm, CFormTextarea, CModal, CModalBody, CModalFooter, CModalHeader, CModalTitle } from '@coreui/react'
import { useState, type FormEvent } from 'react'
import { ErrorAlert } from './ErrorAlert'
import { fieldErrorsOf } from './fieldErrors'

interface Props {
  /** e.g. "purchase PUR-000004" */
  documentLabel: string
  /** What happens to the stock, shown before confirming. */
  effect: string
  pending: boolean
  error: unknown
  onConfirm: (reason: string, done: () => void) => void
}

/** HU-07 / HU-09: asks for the mandatory reason and confirms the cancellation. */
export function CancelDocumentButton({ documentLabel, effect, pending, error, onConfirm }: Props) {
  const [open, setOpen] = useState(false)
  const [reason, setReason] = useState('')
  const errors = fieldErrorsOf(error)

  const submit = (event: FormEvent) => {
    event.preventDefault()
    onConfirm(reason, () => {
      setOpen(false)
      setReason('')
    })
  }

  return (
    <>
      <CButton color="danger" variant="outline" size="sm" onClick={() => setOpen(true)}>
        Cancel document
      </CButton>
      {open && (
        <CModal visible onClose={() => setOpen(false)} aria-labelledby="cancel-document-title">
          <CForm onSubmit={submit} noValidate>
            <CModalHeader>
              <CModalTitle id="cancel-document-title">Cancel {documentLabel}</CModalTitle>
            </CModalHeader>
            <CModalBody>
              <ErrorAlert error={error} />
              <p className="small text-body-secondary">{effect} The document stays visible as cancelled.</p>
              <CFormTextarea
                id="cancel-reason"
                label="Reason"
                rows={3}
                value={reason}
                onChange={(event) => setReason(event.target.value)}
                invalid={Boolean(errors.Reason)}
                feedbackInvalid={errors.Reason?.join(' ')}
              />
            </CModalBody>
            <CModalFooter>
              <CButton color="secondary" variant="outline" onClick={() => setOpen(false)}>
                Keep document
              </CButton>
              <CButton color="danger" type="submit" disabled={pending}>
                {pending ? 'Cancelling…' : 'Confirm cancellation'}
              </CButton>
            </CModalFooter>
          </CForm>
        </CModal>
      )}
    </>
  )
}
