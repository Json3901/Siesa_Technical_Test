import { CCard, CCardBody, CCardHeader, CSpinner, CTable, CTableBody, CTableDataCell, CTableHead, CTableHeaderCell, CTableRow } from '@coreui/react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useParams } from 'react-router-dom'
import { useDependencies } from '../../../di/dependenciesContext'
import { CancelDocumentButton } from '../../components/CancelDocumentButton'
import { DocumentHeader } from '../../components/DocumentHeader'
import { ErrorAlert } from '../../components/ErrorAlert'
import { formatMoney } from '../../formatting'

/** HU-10: purchase detail with its lines. */
export default function PurchaseDetailPage() {
  const id = Number(useParams().id)
  const { purchases } = useDependencies()
  const { data: purchase, isPending, error } = useQuery({ queryKey: ['purchases', 'detail', id], queryFn: () => purchases.get(id) })
  const queryClient = useQueryClient()
  const cancel = useMutation({
    mutationFn: (reason: string) => purchases.cancel(id, reason),
    onSuccess: (cancelled) => {
      queryClient.setQueryData(['purchases', 'detail', id], cancelled)
      // The list and every stock view changed.
      return Promise.all([
        queryClient.invalidateQueries({ queryKey: ['purchases', 'list'] }),
        queryClient.invalidateQueries({ queryKey: ['products'] }),
      ])
    },
  })

  return (
    <CCard className="mb-4">
      <CCardHeader className="d-flex justify-content-between align-items-center">
        <strong>Purchase {purchase?.number}</strong>
        <div className="d-flex gap-3 align-items-center">
          {purchase?.status === 'Confirmed' && (
            <CancelDocumentButton
              documentLabel={`purchase ${purchase.number}`}
              effect="Its units will be taken out of stock at their original cost."
              pending={cancel.isPending}
              error={cancel.error}
              onConfirm={(reason, done) => cancel.mutate(reason, { onSuccess: done })}
            />
          )}
          <Link to="/purchases">Back to purchases</Link>
        </div>
      </CCardHeader>
      <CCardBody>
        <ErrorAlert error={error} />
        {isPending && <CSpinner size="sm" role="status" aria-label="Loading purchase" />}
        {purchase && (
          <>
            <DocumentHeader
              partnerLabel="Supplier"
              partnerName={purchase.supplierName}
              status={purchase.status}
              createdAt={purchase.createdAt}
              totalAmount={purchase.totalAmount}
              cancelledAt={purchase.cancelledAt}
              cancellationReason={purchase.cancellationReason}
            />
            <CTable responsive small align="middle">
              <CTableHead>
                <CTableRow>
                  <CTableHeaderCell>SKU</CTableHeaderCell>
                  <CTableHeaderCell>Product</CTableHeaderCell>
                  <CTableHeaderCell className="text-end">Quantity</CTableHeaderCell>
                  <CTableHeaderCell className="text-end">Unit cost</CTableHeaderCell>
                  <CTableHeaderCell className="text-end">Line total</CTableHeaderCell>
                </CTableRow>
              </CTableHead>
              <CTableBody>
                {purchase.lines.map((line) => (
                  <CTableRow key={line.productId}>
                    <CTableDataCell className="font-monospace">{line.sku}</CTableDataCell>
                    <CTableDataCell>{line.productName}</CTableDataCell>
                    <CTableDataCell className="text-end">{line.quantity}</CTableDataCell>
                    <CTableDataCell className="text-end">{formatMoney(line.unitCost)}</CTableDataCell>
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
