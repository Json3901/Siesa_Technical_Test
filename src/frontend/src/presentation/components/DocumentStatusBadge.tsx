import { CBadge } from '@coreui/react'
import type { DocumentStatus } from '../../domain/documents/Document'

export function DocumentStatusBadge({ status }: { status: DocumentStatus }) {
  return <CBadge color={status === 'Confirmed' ? 'success' : 'secondary'}>{status}</CBadge>
}
