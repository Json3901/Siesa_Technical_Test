import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { HttpResponse, http } from 'msw'
import { Route, Routes } from 'react-router-dom'
import { validateCancellation } from '../../application/use-cases/documents/cancellation'
import { renderWithProviders } from '../../test/render'
import { server } from '../../test/server'
import PurchaseDetailPage from './purchases/PurchaseDetailPage'
import SaleDetailPage from './sales/SaleDetailPage'

const document = (overrides: Record<string, unknown>) => ({
  status: 'Confirmed',
  totalAmount: 600,
  lineCount: 1,
  createdAt: '2026-12-04T10:00:00Z',
  cancelledAt: null,
  cancellationReason: null,
  lines: [],
  ...overrides,
})

const renderAt = (route: string) =>
  renderWithProviders(
    <Routes>
      <Route path="/purchases/:id" element={<PurchaseDetailPage />} />
      <Route path="/sales/:id" element={<SaleDetailPage />} />
    </Routes>,
    { route },
  )

describe('document cancellation (HU-07, HU-09)', () => {
  it('cancels a sale with a reason and shows it as cancelled', async () => {
    const user = userEvent.setup()
    let body: unknown
    const sale = document({ id: 9, number: 'SAL-000009', customerName: 'Jane Doe' })
    server.use(
      http.get('*/api/sales/9', () => HttpResponse.json(sale)),
      http.post('*/api/sales/9/cancel', async ({ request }) => {
        body = await request.json()
        return HttpResponse.json({ ...sale, status: 'Cancelled', cancelledAt: '2026-12-04T12:00:00Z', cancellationReason: 'Customer returned order' })
      }),
    )
    renderAt('/sales/9')

    await user.click(await screen.findByRole('button', { name: 'Cancel document' }))
    expect(screen.getByText('Cancel sale SAL-000009')).toBeInTheDocument()
    await user.type(screen.getByLabelText('Reason'), '  Customer returned order ')
    await user.click(screen.getByRole('button', { name: 'Confirm cancellation' }))

    expect(await screen.findByText('Customer returned order')).toBeInTheDocument()
    expect(body).toEqual({ reason: 'Customer returned order' })
    expect(screen.queryByRole('button', { name: 'Cancel document' })).not.toBeInTheDocument()
    expect(screen.queryByText('Cancel sale SAL-000009')).not.toBeInTheDocument()
  })

  it('asks for a reason before calling the API, and can be dismissed', async () => {
    const user = userEvent.setup()
    server.use(http.get('*/api/sales/9', () => HttpResponse.json(document({ id: 9, number: 'SAL-000009', customerName: 'Jane' }))))
    renderAt('/sales/9')

    await user.click(await screen.findByRole('button', { name: 'Cancel document' }))
    await user.click(screen.getByRole('button', { name: 'Confirm cancellation' }))
    expect(await screen.findByText('Reason is required.')).toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Keep document' }))
    await waitFor(() => expect(screen.queryByLabelText('Reason')).not.toBeInTheDocument())
  })

  it('shows why a purchase cannot be cancelled', async () => {
    const user = userEvent.setup()
    server.use(
      http.get('*/api/purchases/4', () => HttpResponse.json(document({ id: 4, number: 'PUR-000004', supplierName: 'ACME' }))),
      http.post('*/api/purchases/4/cancel', () =>
        HttpResponse.json(
          { title: 'Insufficient stock', detail: "Cannot cancel purchase: insufficient stock to reverse product 'LAP-1' (available 4, requested 10).", status: 409 },
          { status: 409 },
        ),
      ),
    )
    renderAt('/purchases/4')

    await user.click(await screen.findByRole('button', { name: 'Cancel document' }))
    await user.type(screen.getByLabelText('Reason'), 'Wrong supplier')
    await user.click(screen.getByRole('button', { name: 'Confirm cancellation' }))

    expect(await screen.findByText(/Cannot cancel purchase: insufficient stock to reverse product 'LAP-1'/)).toBeInTheDocument()
    expect(screen.getByLabelText('Reason')).toBeInTheDocument()
  })

  it('cancels a purchase', async () => {
    const user = userEvent.setup()
    const purchase = document({ id: 4, number: 'PUR-000004', supplierName: 'ACME' })
    server.use(
      http.get('*/api/purchases/4', () => HttpResponse.json(purchase)),
      http.post('*/api/purchases/4/cancel', () =>
        HttpResponse.json({ ...purchase, status: 'Cancelled', cancelledAt: '2026-12-04T12:00:00Z', cancellationReason: 'Wrong supplier' }),
      ),
    )
    renderAt('/purchases/4')

    await user.click(await screen.findByRole('button', { name: 'Cancel document' }))
    await user.type(screen.getByLabelText('Reason'), 'Wrong supplier')
    await user.click(screen.getByRole('button', { name: 'Confirm cancellation' }))

    expect(await screen.findByText('Wrong supplier')).toBeInTheDocument()
  })

  it('validates the reason length like the backend', () => {
    expect(validateCancellation('ok')).toEqual({})
    expect(validateCancellation('a'.repeat(501))).toEqual({ Reason: ['Reason must be at most 500 characters.'] })
  })
})
