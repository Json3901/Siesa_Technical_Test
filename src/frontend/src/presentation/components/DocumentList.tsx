import {
  CCol,
  CFormSelect,
  CRow,
  CSpinner,
  CTable,
  CTableBody,
  CTableDataCell,
  CTableHead,
  CTableHeaderCell,
  CTableRow,
} from '@coreui/react'
import { Link } from 'react-router-dom'
import type { Partner } from '../../domain/catalog/Partner'
import type { DocumentStatus } from '../../domain/documents/Document'
import { formatDateTime, formatMoney } from '../formatting'
import { DocumentStatusBadge } from './DocumentStatusBadge'
import { ErrorAlert } from './ErrorAlert'

/** Columns shared by the purchases list and the sales list (HU-10, HU-11). */
export interface DocumentRow {
  id: number
  number: string
  partnerName: string
  status: DocumentStatus
  totalAmount: number
  lineCount: number
  createdAt: string
}

export interface DocumentListFilter {
  partnerId?: number
  status?: DocumentStatus
}

interface Props {
  partnerLabel: string
  partners: Partner[]
  filter: DocumentListFilter
  onFilterChange: (filter: DocumentListFilter) => void
  rows: DocumentRow[] | undefined
  isPending: boolean
  error: unknown
  /** Detail route prefix, e.g. `/purchases`. */
  basePath: string
}

/** Filters (partner and status) and table of documents, newest first as returned by the API. */
export function DocumentList({ partnerLabel, partners, filter, onFilterChange, rows, isPending, error, basePath }: Props) {
  return (
    <>
      <CRow className="g-2 mb-3">
        <CCol md={6}>
          <CFormSelect
            aria-label={partnerLabel}
            value={filter.partnerId ?? ''}
            onChange={(event) => onFilterChange({ ...filter, partnerId: event.target.value ? Number(event.target.value) : undefined })}
            options={[
              { label: `All ${partnerLabel.toLowerCase()}s`, value: '' },
              ...partners.map((partner) => ({ label: partner.name, value: String(partner.id) })),
            ]}
          />
        </CCol>
        <CCol md={6}>
          <CFormSelect
            aria-label="Document status"
            value={filter.status ?? ''}
            onChange={(event) => onFilterChange({ ...filter, status: (event.target.value || undefined) as DocumentStatus | undefined })}
            options={[
              { label: 'All statuses', value: '' },
              { label: 'Confirmed', value: 'Confirmed' },
              { label: 'Cancelled', value: 'Cancelled' },
            ]}
          />
        </CCol>
      </CRow>

      <ErrorAlert error={error} />
      {isPending && <CSpinner size="sm" role="status" aria-label="Loading documents" />}
      {rows && rows.length === 0 && <p className="text-body-secondary mb-0">No documents found.</p>}
      {rows && rows.length > 0 && (
        <CTable hover responsive align="middle" small>
          <CTableHead>
            <CTableRow>
              <CTableHeaderCell>Number</CTableHeaderCell>
              <CTableHeaderCell>Date</CTableHeaderCell>
              <CTableHeaderCell>{partnerLabel}</CTableHeaderCell>
              <CTableHeaderCell className="text-end">Lines</CTableHeaderCell>
              <CTableHeaderCell className="text-end">Total</CTableHeaderCell>
              <CTableHeaderCell>Status</CTableHeaderCell>
            </CTableRow>
          </CTableHead>
          <CTableBody>
            {rows.map((row) => (
              <CTableRow key={row.id}>
                <CTableDataCell className="font-monospace">
                  <Link to={`${basePath}/${row.id}`}>{row.number}</Link>
                </CTableDataCell>
                <CTableDataCell>{formatDateTime(row.createdAt)}</CTableDataCell>
                <CTableDataCell>{row.partnerName}</CTableDataCell>
                <CTableDataCell className="text-end">{row.lineCount}</CTableDataCell>
                <CTableDataCell className="text-end">{formatMoney(row.totalAmount)}</CTableDataCell>
                <CTableDataCell>
                  <DocumentStatusBadge status={row.status} />
                </CTableDataCell>
              </CTableRow>
            ))}
          </CTableBody>
        </CTable>
      )}
    </>
  )
}
