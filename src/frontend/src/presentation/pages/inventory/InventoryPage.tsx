import {
  CAlert,
  CBadge,
  CButton,
  CCard,
  CCardBody,
  CCardHeader,
  CCol,
  CFormCheck,
  CFormInput,
  CRow,
  CSpinner,
  CTable,
  CTableBody,
  CTableDataCell,
  CTableFoot,
  CTableHead,
  CTableHeaderCell,
  CTableRow,
} from '@coreui/react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import type { AdjustmentDraft } from '../../../application/use-cases/inventory/inventoryUseCases'
import { totalInventoryValue, type InventoryAdjustment, type InventoryItem } from '../../../domain/inventory/Inventory'
import { useDependencies } from '../../../di/dependenciesContext'
import { ErrorAlert } from '../../components/ErrorAlert'
import { formatCost, formatMoney } from '../../formatting'
import { AdjustmentModal } from './AdjustmentModal'

/** HU-03: stock, average cost, valuation and low-stock alerts. HU-05: manual adjustments. */
export default function InventoryPage() {
  const { inventory } = useDependencies()
  const [search, setSearch] = useState('')
  const [lowStockOnly, setLowStockOnly] = useState(false)
  const { data: items, isPending, error } = useQuery({
    // Stock changes with every document, so this lives under the products key and refreshes with it.
    queryKey: ['products', 'inventory', { search, lowStockOnly }],
    queryFn: () => inventory.list({ search, lowStockOnly }),
  })
  const queryClient = useQueryClient()
  const [adjusting, setAdjusting] = useState<InventoryItem | null>(null)
  const [recorded, setRecorded] = useState<InventoryAdjustment | null>(null)
  const adjust = useMutation({
    mutationFn: (draft: AdjustmentDraft) => inventory.adjust(draft),
    onSuccess: (adjustment) => {
      setRecorded(adjustment)
      setAdjusting(null)
      return queryClient.invalidateQueries({ queryKey: ['products'] })
    },
  })
  const openAdjustment = (item: InventoryItem) => {
    adjust.reset()
    setRecorded(null)
    setAdjusting(item)
  }

  return (
    <CCard className="mb-4">
      <CCardHeader>
        <strong>Inventory</strong>
      </CCardHeader>
      <CCardBody>
        <CRow className="g-2 mb-3 align-items-center">
          <CCol md={8}>
            <CFormInput
              aria-label="Search inventory"
              placeholder="Search by SKU or name"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
            />
          </CCol>
          <CCol md={4}>
            <CFormCheck
              id="low-stock-only"
              label="Low stock only"
              checked={lowStockOnly}
              onChange={(event) => setLowStockOnly(event.target.checked)}
            />
          </CCol>
        </CRow>

        {recorded && (
          <CAlert color="success" role="status">
            Adjustment <strong>{recorded.number}</strong> recorded for {recorded.sku}: stock {recorded.balanceAfter}, average cost{' '}
            {formatCost(recorded.averageCostAfter)}.
          </CAlert>
        )}
        <ErrorAlert error={error} />
        {isPending && <CSpinner size="sm" role="status" aria-label="Loading inventory" />}
        {items && items.length === 0 && <p className="text-body-secondary mb-0">No products found.</p>}
        {items && items.length > 0 && (
          <CTable hover responsive align="middle" small>
            <CTableHead>
              <CTableRow>
                <CTableHeaderCell>SKU</CTableHeaderCell>
                <CTableHeaderCell>Name</CTableHeaderCell>
                <CTableHeaderCell className="text-end">Stock</CTableHeaderCell>
                <CTableHeaderCell className="text-end">Minimum</CTableHeaderCell>
                <CTableHeaderCell className="text-end">Average cost</CTableHeaderCell>
                <CTableHeaderCell className="text-end">Inventory value</CTableHeaderCell>
                <CTableHeaderCell>Alert</CTableHeaderCell>
                <CTableHeaderCell />
              </CTableRow>
            </CTableHead>
            <CTableBody>
              {items.map((item) => (
                <CTableRow key={item.productId}>
                  <CTableDataCell className="font-monospace">
                    <Link to={`/products/${item.productId}/movements`} title="View stock ledger">
                      {item.sku}
                    </Link>
                  </CTableDataCell>
                  <CTableDataCell>
                    {item.name} {!item.isActive && <CBadge color="secondary">Inactive</CBadge>}
                  </CTableDataCell>
                  <CTableDataCell className="text-end">{item.currentStock}</CTableDataCell>
                  <CTableDataCell className="text-end">{item.minStockThreshold}</CTableDataCell>
                  <CTableDataCell className="text-end">{formatCost(item.averageCost)}</CTableDataCell>
                  <CTableDataCell className="text-end">{formatMoney(item.inventoryValue)}</CTableDataCell>
                  <CTableDataCell>
                    <CBadge color={item.lowStock ? 'danger' : 'success'}>{item.lowStock ? 'Low stock' : 'OK'}</CBadge>
                  </CTableDataCell>
                  <CTableDataCell className="text-end">
                    {item.isActive && (
                      <CButton color="link" size="sm" onClick={() => openAdjustment(item)} aria-label={`Adjust ${item.sku}`}>
                        Adjust
                      </CButton>
                    )}
                  </CTableDataCell>
                </CTableRow>
              ))}
            </CTableBody>
            <CTableFoot>
              <CTableRow>
                <CTableHeaderCell colSpan={5} className="text-end">
                  Total value
                </CTableHeaderCell>
                <CTableHeaderCell className="text-end" data-testid="inventory-total">
                  {formatMoney(totalInventoryValue(items))}
                </CTableHeaderCell>
                <CTableDataCell colSpan={2} />
              </CTableRow>
            </CTableFoot>
          </CTable>
        )}
      </CCardBody>
      {adjusting && (
        <AdjustmentModal
          item={adjusting}
          saving={adjust.isPending}
          error={adjust.error}
          onSubmit={(draft) => adjust.mutate(draft)}
          onClose={() => setAdjusting(null)}
        />
      )}
    </CCard>
  )
}
