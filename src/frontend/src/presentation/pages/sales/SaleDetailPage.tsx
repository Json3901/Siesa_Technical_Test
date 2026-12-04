import { CCard, CCardBody, CCardHeader, CSpinner, CTable, CTableBody, CTableDataCell, CTableHead, CTableHeaderCell, CTableRow } from '@coreui/react'
import { useQuery } from '@tanstack/react-query'
import { Link, useParams } from 'react-router-dom'
import { useDependencies } from '../../../di/dependenciesContext'
import { DocumentHeader } from '../../components/DocumentHeader'
import { ErrorAlert } from '../../components/ErrorAlert'
import { formatMoney } from '../../formatting'

/** HU-11: sale detail with the prices frozen at confirmation time (RN-06). */
export default function SaleDetailPage() {
  const id = Number(useParams().id)
  const { sales } = useDependencies()
  const { data: sale, isPending, error } = useQuery({ queryKey: ['sales', 'detail', id], queryFn: () => sales.get(id) })

  return (
    <CCard className="mb-4">
      <CCardHeader className="d-flex justify-content-between align-items-center">
        <strong>Sale {sale?.number}</strong>
        <Link to="/sales">Back to sales</Link>
      </CCardHeader>
      <CCardBody>
        <ErrorAlert error={error} />
        {isPending && <CSpinner size="sm" role="status" aria-label="Loading sale" />}
        {sale && (
          <>
            <DocumentHeader
              partnerLabel="Customer"
              partnerName={sale.customerName}
              status={sale.status}
              createdAt={sale.createdAt}
              totalAmount={sale.totalAmount}
              cancelledAt={sale.cancelledAt}
              cancellationReason={sale.cancellationReason}
            />
            <CTable responsive small align="middle">
              <CTableHead>
                <CTableRow>
                  <CTableHeaderCell>SKU</CTableHeaderCell>
                  <CTableHeaderCell>Product</CTableHeaderCell>
                  <CTableHeaderCell className="text-end">Quantity</CTableHeaderCell>
                  <CTableHeaderCell className="text-end">Unit price</CTableHeaderCell>
                  <CTableHeaderCell className="text-end">Line total</CTableHeaderCell>
                </CTableRow>
              </CTableHead>
              <CTableBody>
                {sale.lines.map((line) => (
                  <CTableRow key={line.productId}>
                    <CTableDataCell className="font-monospace">{line.sku}</CTableDataCell>
                    <CTableDataCell>{line.productName}</CTableDataCell>
                    <CTableDataCell className="text-end">{line.quantity}</CTableDataCell>
                    <CTableDataCell className="text-end">{formatMoney(line.unitPrice)}</CTableDataCell>
                    <CTableDataCell className="text-end">{formatMoney(line.lineTotal)}</CTableDataCell>
                  </CTableRow>
                ))}
              </CTableBody>
            </CTable>
          </>
        )}
      </CCardBody>
    </CCard>
  )
}
