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
import { partnerLabels, type Partner, type PartnerInput, type PartnerKind } from '../../../domain/catalog/Partner'
import { ErrorAlert } from '../../components/ErrorAlert'
import { StatusFilter } from '../../components/StatusFilter'
import { toIsActive, type StatusFilterValue } from '../../components/statusFilterValue'
import { usePartnerMutations, usePartners } from '../../hooks/usePartners'
import { PartnerFormModal } from './PartnerFormModal'

type Editing = { partner: Partner | null } | null

/** HU-02: list, search, create, edit and activate/deactivate suppliers or customers. */
export function PartnersPage({ kind }: { kind: PartnerKind }) {
  const { plural, singular } = partnerLabels[kind]
  const [search, setSearch] = useState('')
  const [status, setStatus] = useState<StatusFilterValue>('all')
  const [editing, setEditing] = useState<Editing>(null)
  const { data: partners, isPending, error } = usePartners(kind, { search, isActive: toIsActive(status) })
  const { create, update, setStatus: changeStatus } = usePartnerMutations(kind)

  const openForm = (partner: Partner | null) => {
    create.reset()
    update.reset()
    setEditing({ partner })
  }

  const save = (input: PartnerInput) => {
    const options = { onSuccess: () => setEditing(null) }
    if (editing?.partner) {
      update.mutate({ id: editing.partner.id, input }, options)
    } else {
      create.mutate(input, options)
    }
  }

  return (
    <CCard className="mb-4">
      <CCardHeader className="d-flex justify-content-between align-items-center">
        <strong>{plural}</strong>
        <CButton color="primary" size="sm" onClick={() => openForm(null)}>
          New {singular}
        </CButton>
      </CCardHeader>
      <CCardBody>
        <CRow className="g-2 mb-3">
          <CCol md={8}>
            <CFormInput
              aria-label={`Search ${kind}`}
              placeholder="Search by name, tax id or email"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
            />
          </CCol>
          <CCol md={4}>
            <StatusFilter value={status} onChange={setStatus} />
          </CCol>
        </CRow>

        <ErrorAlert error={error ?? changeStatus.error} />
        {isPending && <CSpinner size="sm" role="status" aria-label={`Loading ${kind}`} />}

        {partners && partners.length === 0 && <p className="text-body-secondary mb-0">No {kind} found.</p>}
        {partners && partners.length > 0 && (
          <CTable hover responsive align="middle" small>
            <CTableHead>
              <CTableRow>
                <CTableHeaderCell>Name</CTableHeaderCell>
                <CTableHeaderCell>Tax id</CTableHeaderCell>
                <CTableHeaderCell>Email</CTableHeaderCell>
                <CTableHeaderCell>Phone</CTableHeaderCell>
                <CTableHeaderCell>Status</CTableHeaderCell>
                <CTableHeaderCell className="text-end">Actions</CTableHeaderCell>
              </CTableRow>
            </CTableHead>
            <CTableBody>
              {partners.map((partner) => (
                <CTableRow key={partner.id}>
                  <CTableDataCell>{partner.name}</CTableDataCell>
                  <CTableDataCell>{partner.taxId ?? '—'}</CTableDataCell>
                  <CTableDataCell>{partner.email ?? '—'}</CTableDataCell>
                  <CTableDataCell>{partner.phone ?? '—'}</CTableDataCell>
                  <CTableDataCell>
                    <CBadge color={partner.isActive ? 'success' : 'secondary'}>{partner.isActive ? 'Active' : 'Inactive'}</CBadge>
                  </CTableDataCell>
                  <CTableDataCell className="text-end text-nowrap">
                    <CButton color="link" size="sm" onClick={() => openForm(partner)} aria-label={`Edit ${partner.name}`}>
                      Edit
                    </CButton>
                    <CButton
                      color="link"
                      size="sm"
                      disabled={changeStatus.isPending}
                      onClick={() => changeStatus.mutate({ id: partner.id, isActive: !partner.isActive })}
                      aria-label={`${partner.isActive ? 'Deactivate' : 'Activate'} ${partner.name}`}
                    >
                      {partner.isActive ? 'Deactivate' : 'Activate'}
                    </CButton>
                  </CTableDataCell>
                </CTableRow>
              ))}
            </CTableBody>
          </CTable>
        )}
      </CCardBody>

      {editing && (
        <PartnerFormModal
          singular={singular}
          partner={editing.partner}
          saving={create.isPending || update.isPending}
          error={editing.partner ? update.error : create.error}
          onSubmit={save}
          onClose={() => setEditing(null)}
        />
      )}
    </CCard>
  )
}
