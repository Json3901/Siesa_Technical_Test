import { CButton, CCard, CCardBody, CCardHeader } from '@coreui/react'
import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useDependencies } from '../../../di/dependenciesContext'
import { DocumentList, type DocumentListFilter } from '../../components/DocumentList'
import { usePartners } from '../../hooks/usePartners'

/** HU-11: sales list filtered by customer and status. */
export default function SalesPage() {
  const { sales } = useDependencies()
  const [filter, setFilter] = useState<DocumentListFilter>({})
  const { data: customers = [] } = usePartners('customers')
  const { data, isPending, error } = useQuery({
    queryKey: ['sales', 'list', filter],
    queryFn: () => sales.list({ customerId: filter.partnerId, status: filter.status }),
  })

  return (
    <CCard className="mb-4">
      <CCardHeader className="d-flex justify-content-between align-items-center">
        <strong>Sales</strong>
        <CButton as={Link} to="/sales/new" color="primary" size="sm">
          New sale
        </CButton>
      </CCardHeader>
      <CCardBody>
        <DocumentList
          partnerLabel="Customer"
          partners={customers}
          filter={filter}
          onFilterChange={setFilter}
          rows={data?.map((row) => ({ ...row, partnerName: row.customerName }))}
          isPending={isPending}
          error={error}
          basePath="/sales"
        />
      </CCardBody>
    </CCard>
  )
}
