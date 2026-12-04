import { CCard, CCardBody, CCardHeader, CSpinner, CTable, CTableBody, CTableDataCell, CTableHead, CTableHeaderCell, CTableRow } from '@coreui/react'
import { useQuery } from '@tanstack/react-query'
import { Link, useParams } from 'react-router-dom'
import { isInbound, referencePath, signedQuantity } from '../../../domain/inventory/Inventory'
import { useDependencies } from '../../../di/dependenciesContext'
import { ErrorAlert } from '../../components/ErrorAlert'
import { formatCost, formatDateTime } from '../../formatting'

/** HU-04: chronological Stock Ledger of one product. */
export default function StockMovementsPage() {
  const productId = Number(useParams().id)
  const { inventory, products } = useDependencies()
  const product = useQuery({ queryKey: ['products', 'detail', productId], queryFn: () => products.get(productId) })
  const movements = useQuery({ queryKey: ['products', 'movements', productId], queryFn: () => inventory.movements(productId) })

  return (
    <CCard className="mb-4">
      <CCardHeader className="d-flex justify-content-between align-items-center">
        <strong>
          Stock ledger {product.data && `· ${product.data.sku} · ${product.data.name} (stock ${product.data.currentStock})`}
        </strong>
        <Link to="/inventory">Back to inventory</Link>
      </CCardHeader>
      <CCardBody>
        <ErrorAlert error={movements.error} />
        {movements.isPending && <CSpinner size="sm" role="status" aria-label="Loading movements" />}
        {movements.data && movements.data.length === 0 && <p className="text-body-secondary mb-0">This product has no movements yet.</p>}
        {movements.data && movements.data.length > 0 && (
          <CTable hover responsive align="middle" small>
            <CTableHead>
              <CTableRow>
                <CTableHeaderCell>Date</CTableHeaderCell>
                <CTableHeaderCell>Type</CTableHeaderCell>
                <CTableHeaderCell>Document</CTableHeaderCell>
                <CTableHeaderCell className="text-end">Quantity</CTableHeaderCell>
                <CTableHeaderCell className="text-end">Unit cost</CTableHeaderCell>
                <CTableHeaderCell className="text-end">Balance</CTableHeaderCell>
                <CTableHeaderCell className="text-end">Average cost after</CTableHeaderCell>
              </CTableRow>
            </CTableHead>
            <CTableBody>
              {movements.data.map((movement) => {
                const path = referencePath(movement)
                return (
                  <CTableRow key={movement.id}>
                    <CTableDataCell>{formatDateTime(movement.createdAt)}</CTableDataCell>
                    <CTableDataCell>{movement.movementType}</CTableDataCell>
                    <CTableDataCell className="font-monospace">
                      {path ? <Link to={path}>{movement.referenceNumber}</Link> : movement.referenceNumber}
                    </CTableDataCell>
                    <CTableDataCell className={`text-end ${isInbound(movement.movementType) ? 'text-success' : 'text-danger'}`}>
                      {signedQuantity(movement)}
                    </CTableDataCell>
                    <CTableDataCell className="text-end">{formatCost(movement.unitCost)}</CTableDataCell>
                    <CTableDataCell className="text-end">{movement.balanceAfter}</CTableDataCell>
                    <CTableDataCell className="text-end">{formatCost(movement.averageCostAfter)}</CTableDataCell>
                  </CTableRow>
                )
              })}
            </CTableBody>
          </CTable>
        )}
      </CCardBody>
    </CCard>
  )
}
