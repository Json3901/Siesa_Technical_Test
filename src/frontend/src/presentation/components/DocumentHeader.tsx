import type { ReactNode } from 'react'
import type { DocumentStatus } from '../../domain/documents/Document'
import { formatDateTime, formatMoney } from '../formatting'
import { DocumentStatusBadge } from './DocumentStatusBadge'

interface Props {
  partnerLabel: string
  partnerName: string
  status: DocumentStatus
  createdAt: string
  totalAmount: number
  cancelledAt: string | null
  cancellationReason: string | null
}

function Field({ label, children, testId }: { label: string; children: ReactNode; testId?: string }) {
  return (
    <>
      <dt className="col-sm-3">{label}</dt>
      <dd className="col-sm-9" data-testid={testId}>
        {children}
      </dd>
    </>
  )
}

/** Header of a purchase or sale. Cancelled documents stay visible with date and reason (RN-07). */
export function DocumentHeader({ partnerLabel, partnerName, status, createdAt, totalAmount, cancelledAt, cancellationReason }: Props) {
  return (
    <dl className="row mb-3">
      <Field label={partnerLabel}>{partnerName}</Field>
      <Field label="Date">{formatDateTime(createdAt)}</Field>
      <Field label="Status">
        <DocumentStatusBadge status={status} />
      </Field>
      <Field label="Total" testId="document-header-total">
        {formatMoney(totalAmount)}
      </Field>
      {cancelledAt && (
        <>
          <Field label="Cancelled at">{formatDateTime(cancelledAt)}</Field>
          <Field label="Reason">{cancellationReason}</Field>
        </>
      )}
    </dl>
  )
}
