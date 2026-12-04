import { CCard, CCardBody, CCardHeader, CSpinner, CTable, CTableBody, CTableDataCell, CTableHead, CTableHeaderCell, CTableRow } from '@coreui/react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useParams } from 'react-router-dom'
import { useDependencies } from '../../../di/dependenciesContext'
import { CancelDocumentButton } from '../../components/CancelDocumentButton'
import { DocumentHeader } from '../../components/DocumentHeader'
import { ErrorAlert } from '../../components/ErrorAlert'
import { formatMoney } from '../../formatting'

/** HU-11: sale detail with the prices frozen at confirmation time (RN-06). */
export default function SaleDetailPage() {
  const id = Number(useParams().id)
  const { sales } = useDependencies()
  const { data: sale, isPending, error } = useQuery({ queryKey: ['sales', 'detail', id], queryFn: () => sales.get(id) })
  const queryClient = useQueryClient()
  const cancel = useMutation({
    mutationFn: (reason: string) => sales.cancel(id, reason),
    onSuccess: (cancelled) => {
      queryClient.setQueryData(['sales', 'detail', id], cancelled)
      // The list and every stock view changed.
      return Promise.all([
        queryClient.invalidateQueries({ queryKey: ['sales', 'list'] }),
        queryClient.invalidateQueries({ queryKey: ['products'] }),
      ])
    },
  })

  return (
    <CCard className="mb-4">
      <CCardHeader className="d-flex justify-content-between align-items-center">
        <strong>Sale {sale?.number}</strong>
        <div className="d-flex gap-3 align-items-center">
          {sale?.status === 'Confirmed' && (
            <CancelDocumentButton
              documentLabel={`sale ${sale.number}`}
              effect="Its units will return to stock at the cost frozen in the sale."
              pending={cancel.isPending}
              error={cancel.error}
              onConfirm={(reason, done) => cancel.mutate(reason, { onSuccess: done })}
            />
          )}
          <Link to="/sales">Back to sales</Link>
        </div>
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
