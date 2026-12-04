import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { HttpResponse, http } from 'msw'
import { Route, Routes } from 'react-router-dom'
import { makePartner } from '../../test/fixtures'
import { renderWithProviders } from '../../test/render'
import { server } from '../../test/server'
import PurchaseDetailPage from './purchases/PurchaseDetailPage'
import PurchasesPage from './purchases/PurchasesPage'
import SaleDetailPage from './sales/SaleDetailPage'
import SalesPage from './sales/SalesPage'

const summary = (overrides: Record<string, unknown> = {}) => ({
  id: 4,
  number: 'PUR-000004',
  status: 'Confirmed',
  totalAmount: 1450,
  lineCount: 2,
  createdAt: '2026-12-04T10:00:00Z',
  cancelledAt: null,
  ...overrides,
})

describe('PurchasesPage (HU-10)', () => {
  it('lists purchases with links and filters by supplier and status', async () => {
    const user = userEvent.setup()
    const urls: string[] = []
    server.use(
      http.get('*/api/suppliers', () => HttpResponse.json([makePartner({ id: 5, name: 'ACME Corp' })])),
      http.get('*/api/purchases', ({ request }) => {
        urls.push(new URL(request.url).search)
        return HttpResponse.json([summary({ supplierId: 5, supplierName: 'ACME Corp' }), summary({ id: 3, number: 'PUR-000003', status: 'Cancelled', supplierName: 'ACME Corp' })])
      }),
    )
    renderWithProviders(<PurchasesPage />)

    expect(await screen.findByRole('link', { name: 'PUR-000004' })).toHaveAttribute('href', '/purchases/4')
    expect(screen.getByText('Cancelled', { selector: '.badge' })).toBeInTheDocument()
    expect(screen.getAllByText('1,450.00', { selector: 'td' })).toHaveLength(2)

    await screen.findByRole('option', { name: 'ACME Corp' })
    await user.selectOptions(screen.getByLabelText('Supplier'), 'ACME Corp')
    await user.selectOptions(screen.getByLabelText('Document status'), 'Cancelled')
    await user.selectOptions(screen.getByLabelText('Document status'), '')

    await waitFor(() => expect(urls).toEqual(['', '?supplierId=5', '?supplierId=5&status=Cancelled', '?supplierId=5']))
  })

  it('tells when there are no purchases', async () => {
    server.use(
      http.get('*/api/suppliers', () => HttpResponse.json([])),
      http.get('*/api/purchases', () => HttpResponse.json([])),
    )
    renderWithProviders(<PurchasesPage />)
    expect(await screen.findByText('No documents found.')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'New purchase' })).toHaveAttribute('href', '/purchases/new')
  })
})

describe('SalesPage (HU-11)', () => {
  it('lists sales and filters by customer', async () => {
    const user = userEvent.setup()
    const urls: string[] = []
    server.use(
      http.get('*/api/customers', () => HttpResponse.json([makePartner({ id: 8, name: 'Jane Doe' })])),
      http.get('*/api/sales', ({ request }) => {
        urls.push(new URL(request.url).search)
        return HttpResponse.json([summary({ id: 9, number: 'SAL-000009', customerName: 'Jane Doe' })])
      }),
    )
    renderWithProviders(<SalesPage />)

    expect(await screen.findByRole('link', { name: 'SAL-000009' })).toHaveAttribute('href', '/sales/9')
    await screen.findByRole('option', { name: 'Jane Doe' })
    await user.selectOptions(screen.getByLabelText('Customer'), 'Jane Doe')
    await user.selectOptions(screen.getByLabelText('Customer'), '')

    await waitFor(() => expect(urls).toEqual(['', '?customerId=8', '']))
  })
})

describe('document detail pages', () => {
  const renderAt = (route: string) =>
    renderWithProviders(
      <Routes>
        <Route path="/purchases/:id" element={<PurchaseDetailPage />} />
        <Route path="/sales/:id" element={<SaleDetailPage />} />
      </Routes>,
      { route },
    )

  it('shows a purchase with its lines', async () => {
    server.use(
      http.get('*/api/purchases/4', () =>
        HttpResponse.json({
          ...summary({ supplierId: 5, supplierName: 'ACME Corp' }),
          cancellationReason: null,
          lines: [{ productId: 1, sku: 'LAP-1', productName: 'Laptop', quantity: 10, unitCost: 140, lineTotal: 1400 }],
        }),
      ),
    )
    renderAt('/purchases/4')

    expect(await screen.findByText('Purchase PUR-000004')).toBeInTheDocument()
    expect(screen.getByText('ACME Corp')).toBeInTheDocument()
    expect(screen.getByText('1,400.00')).toBeInTheDocument()
    expect(screen.queryByText('Reason')).not.toBeInTheDocument()
  })

  it('shows a cancelled sale with frozen prices and its reason (RN-06, RN-07)', async () => {
    server.use(
      http.get('*/api/sales/9', () =>
        HttpResponse.json({
          ...summary({ id: 9, number: 'SAL-000009', customerName: 'Jane Doe', status: 'Cancelled', totalAmount: 600 }),
          cancelledAt: '2026-12-04T12:00:00Z',
          cancellationReason: 'Customer returned the goods',
          lines: [{ productId: 1, sku: 'LAP-1', productName: 'Laptop', quantity: 3, unitPrice: 200, unitCostSnapshot: 120, lineTotal: 600 }],
        }),
      ),
    )
    renderAt('/sales/9')

    expect(await screen.findByText('Sale SAL-000009')).toBeInTheDocument()
    expect(screen.getByText('200.00')).toBeInTheDocument()
    expect(screen.getByTestId('document-header-total')).toHaveTextContent('600.00')
    expect(screen.getByText('Customer returned the goods')).toBeInTheDocument()
  })

  it('shows the error of a missing document', async () => {
    server.use(
      http.get('*/api/sales/1', () => HttpResponse.json({ title: 'Not found', detail: "Sale '1' was not found.", status: 404 }, { status: 404 })),
    )
    renderAt('/sales/1')
    expect(await screen.findByRole('alert')).toHaveTextContent("Sale '1' was not found.")
  })
})
