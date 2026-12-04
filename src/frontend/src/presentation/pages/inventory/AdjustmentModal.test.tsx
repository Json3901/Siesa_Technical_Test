import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { HttpResponse, http } from 'msw'
import { validateAdjustment } from '../../../application/use-cases/inventory/inventoryUseCases'
import type { InventoryItem } from '../../../domain/inventory/Inventory'
import { renderWithProviders } from '../../../test/render'
import { server } from '../../../test/server'
import InventoryPage from './InventoryPage'

const item: InventoryItem = {
  productId: 3,
  sku: 'LAP-1',
  name: 'Laptop',
  isActive: true,
  currentStock: 8,
  averageCost: 40,
  inventoryValue: 320,
  minStockThreshold: 2,
  lowStock: false,
}

describe('inventory adjustments (HU-05)', () => {
  beforeEach(() =>
    server.use(http.get('*/api/inventory', () => HttpResponse.json([item, { ...item, productId: 4, sku: 'OLD-1', isActive: false }]))),
  )

  it('records an entry with its cost and shows the new balance', async () => {
    const user = userEvent.setup()
    let body: unknown
    server.use(
      http.post('*/api/inventory-adjustments', async ({ request }) => {
        body = await request.json()
        return HttpResponse.json(
          { id: 2, number: 'ADJ-000002', productId: 3, sku: 'LAP-1', type: 'In', quantity: 2, unitCost: 50, reason: 'Found', balanceAfter: 10, averageCostAfter: 42, createdAt: '2026-12-04T10:00:00Z' },
          { status: 201 },
        )
      }),
    )
    renderWithProviders(<InventoryPage />)

    // Inactive products cannot be adjusted (RN-10).
    expect(screen.queryByRole('button', { name: 'Adjust OLD-1' })).not.toBeInTheDocument()
    await user.click(await screen.findByRole('button', { name: 'Adjust LAP-1' }))
    await user.clear(screen.getByLabelText('Quantity'))
    await user.type(screen.getByLabelText('Quantity'), '2')
    await user.type(screen.getByLabelText('Unit cost'), '50')
    await user.type(screen.getByLabelText('Reason'), ' Found in physical count ')
    await user.click(screen.getByRole('button', { name: 'Record adjustment' }))

    expect(await screen.findByText('ADJ-000002')).toBeInTheDocument()
    expect(screen.getByRole('status')).toHaveTextContent('stock 10, average cost 42.00')
    expect(body).toEqual({ productId: 3, type: 'In', quantity: 2, unitCost: 50, reason: 'Found in physical count' })
    expect(screen.queryByText('Adjust LAP-1 (stock 8)')).not.toBeInTheDocument()
  })

  it('records an exit without cost and shows the insufficient stock conflict', async () => {
    const user = userEvent.setup()
    let body: unknown
    server.use(
      http.post('*/api/inventory-adjustments', async ({ request }) => {
        body = await request.json()
        return HttpResponse.json(
          { title: 'Insufficient stock', detail: "Insufficient stock for product 'LAP-1' (available 8, requested 9).", status: 409 },
          { status: 409 },
        )
      }),
    )
    renderWithProviders(<InventoryPage />)

    await user.click(await screen.findByRole('button', { name: 'Adjust LAP-1' }))
    await user.selectOptions(screen.getByLabelText('Type'), 'Out')
    expect(screen.queryByLabelText('Unit cost')).not.toBeInTheDocument()
    expect(screen.getByText(/current average cost \(40\.00\)/)).toBeInTheDocument()
    await user.clear(screen.getByLabelText('Quantity'))
    await user.type(screen.getByLabelText('Quantity'), '9')
    await user.type(screen.getByLabelText('Reason'), 'Damaged units')
    await user.click(screen.getByRole('button', { name: 'Record adjustment' }))

    await waitFor(() => expect(screen.getAllByRole('alert')[0]).toHaveTextContent("Insufficient stock for product 'LAP-1'"))
    expect(body).toEqual({ productId: 3, type: 'Out', quantity: 9, unitCost: null, reason: 'Damaged units' })
  })

  it('validates on the client and can be closed', async () => {
    const user = userEvent.setup()
    renderWithProviders(<InventoryPage />)

    await user.click(await screen.findByRole('button', { name: 'Adjust LAP-1' }))
    await user.clear(screen.getByLabelText('Quantity'))
    await user.click(screen.getByRole('button', { name: 'Record adjustment' }))

    expect(await screen.findByText('Reason is required.')).toBeInTheDocument()
    expect(screen.getByText('Unit cost must be a number ≥ 0 with at most 2 decimals.')).toBeInTheDocument()
    expect(screen.getByText('Quantity must be a whole number greater than 0.')).toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Dismiss' }))
    await waitFor(() => expect(screen.queryByLabelText('Reason')).not.toBeInTheDocument())
  })

  it('mirrors the backend rules', () => {
    const draft = { productId: 1, type: 'Out' as const, quantity: '2', unitCost: '', reason: 'Lost' }
    expect(validateAdjustment(draft)).toEqual({})
    expect(validateAdjustment({ ...draft, type: 'In', unitCost: '1.234' })).toEqual({
      UnitCost: ['Unit cost must be a number ≥ 0 with at most 2 decimals.'],
    })
    expect(validateAdjustment({ ...draft, reason: 'a'.repeat(501) }).Reason).toEqual(['Reason must be at most 500 characters.'])
  })
})
