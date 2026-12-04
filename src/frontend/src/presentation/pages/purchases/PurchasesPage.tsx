import { CButton, CCard, CCardBody, CCardHeader } from '@coreui/react'
import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useDependencies } from '../../../di/dependenciesContext'
import { DocumentList, type DocumentListFilter } from '../../components/DocumentList'
import { usePartners } from '../../hooks/usePartners'

/** HU-10: purchases list filtered by supplier and status. */
export default function PurchasesPage() {
  const { purchases } = useDependencies()
  const [filter, setFilter] = useState<DocumentListFilter>({})
  const { data: suppliers = [] } = usePartners('suppliers')
  const { data, isPending, error } = useQuery({
    queryKey: ['purchases', 'list', filter],
    queryFn: () => purchases.list({ supplierId: filter.partnerId, status: filter.status }),
  })

  return (
    <CCard className="mb-4">
      <CCardHeader className="d-flex justify-content-between align-items-center">
        <strong>Purchases</strong>
        <CButton as={Link} to="/purchases/new" color="primary" size="sm">
          New purchase
        </CButton>
      </CCardHeader>
      <CCardBody>
        <DocumentList
          partnerLabel="Supplier"
          partners={suppliers}
          filter={filter}
          onFilterChange={setFilter}
          rows={data?.map((row) => ({ ...row, partnerName: row.supplierName }))}
          isPending={isPending}
          error={error}
          basePath="/purchases"
        />
      </CCardBody>
    </CCard>
  )
}
