import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { HttpResponse, http } from 'msw'
import { Route, Routes } from 'react-router-dom'
import { makeInventoryUseCases } from '../../../application/use-cases/inventory/inventoryUseCases'
import type { InventoryItem, StockMovement } from '../../../domain/inventory/Inventory'
import { isInbound, referencePath, signedQuantity, totalInventoryValue } from '../../../domain/inventory/Inventory'
import { HttpClient } from '../../../infrastructure/http/HttpClient'
import { HttpInventoryGateway } from '../../../infrastructure/gateways/HttpInventoryGateway'
import { makeProduct } from '../../../test/fixtures'
import { renderWithProviders } from '../../../test/render'
import { server } from '../../../test/server'
import InventoryPage from './InventoryPage'
import StockMovementsPage from './StockMovementsPage'

const item = (overrides: Partial<InventoryItem>): InventoryItem => ({
  productId: 1,
  sku: 'LAP-1',
  name: 'Laptop',
  isActive: true,
  currentStock: 3,
  averageCost: 50,
  inventoryValue: 150,
  minStockThreshold: 5,
  lowStock: true,
  ...overrides,
})

const movement = (overrides: Partial<StockMovement>): StockMovement => ({
  id: 1,
  movementType: 'PurchaseIn',
  quantity: 10,
  unitCost: 120,
  balanceAfter: 10,
  averageCostAfter: 120,
  referenceType: 'Purchase',
  referenceId: 4,
  referenceNumber: 'PUR-000004',
  createdAt: '2026-12-04T10:00:00Z',
  ...overrides,
})

describe('InventoryPage (HU-03)', () => {
  it('shows valuation and low-stock alerts and sends the filters', async () => {
    const user = userEvent.setup()
    const urls: string[] = []
    server.use(
      http.get('*/api/inventory', ({ request }) => {
        urls.push(new URL(request.url).search)
        return HttpResponse.json([
          item({}),
          item({ productId: 2, sku: 'MOU-1', name: 'Mouse', isActive: false, currentStock: 10, inventoryValue: 20.5, lowStock: false }),
        ])
      }),
    )
    renderWithProviders(<InventoryPage />)

    expect(await screen.findByText('Low stock')).toBeInTheDocument()
    expect(screen.getByText('OK')).toBeInTheDocument()
    expect(screen.getByText('Inactive')).toBeInTheDocument()
    expect(screen.getByTestId('inventory-total')).toHaveTextContent('170.50')
    expect(screen.getByRole('link', { name: 'LAP-1' })).toHaveAttribute('href', '/products/1/movements')

    await user.click(screen.getByLabelText('Low stock only'))
    await user.type(screen.getByLabelText('Search inventory'), 'la')

    await waitFor(() => expect(urls).toContain('?search=la&lowStockOnly=true'))
    expect(urls[0]).toBe('')
  })

  it('tells when nothing matches', async () => {
    server.use(http.get('*/api/inventory', () => HttpResponse.json([])))
    renderWithProviders(<InventoryPage />)
    expect(await screen.findByText('No products found.')).toBeInTheDocument()
  })
})

describe('StockMovementsPage (HU-04)', () => {
  const renderLedger = () =>
    renderWithProviders(
      <Routes>
        <Route path="/products/:id/movements" element={<StockMovementsPage />} />
      </Routes>,
      { route: '/products/1/movements' },
    )

  it('lists the ledger with signed quantities and links to the documents', async () => {
    server.use(
      http.get('*/api/products/1', () => HttpResponse.json(makeProduct({ currentStock: 7 }))),
      http.get('*/api/products/1/stock-movements', () =>
        HttpResponse.json([
          movement({}),
          movement({ id: 2, movementType: 'SaleOut', quantity: 3, balanceAfter: 7, referenceType: 'Sale', referenceId: 9, referenceNumber: 'SAL-000009' }),
          movement({ id: 3, movementType: 'AdjustmentIn', quantity: 1, balanceAfter: 8, referenceType: 'InventoryAdjustment', referenceId: 2, referenceNumber: 'ADJ-000002' }),
        ]),
      ),
    )
    renderLedger()

    expect(await screen.findByRole('link', { name: 'PUR-000004' })).toHaveAttribute('href', '/purchases/4')
    expect(screen.getByRole('link', { name: 'SAL-000009' })).toHaveAttribute('href', '/sales/9')
    expect(screen.getByText('ADJ-000002')).not.toHaveAttribute('href')
    expect(screen.getByText('-3')).toBeInTheDocument()
    expect(screen.getByText('+10')).toBeInTheDocument()
    expect(await screen.findByText(/LAP-1 · Laptop \(stock 7\)/)).toBeInTheDocument()
  })

  it('shows an empty ledger and a missing product', async () => {
    server.use(
      http.get('*/api/products/1', () => HttpResponse.json(makeProduct())),
      http.get('*/api/products/1/stock-movements', () => HttpResponse.json([])),
    )
    const { unmount } = renderLedger()
    expect(await screen.findByText('This product has no movements yet.')).toBeInTheDocument()
    unmount()

    server.use(
      http.get('*/api/products/1/stock-movements', () =>
        HttpResponse.json({ title: 'Not found', detail: "Product '1' was not found.", status: 404 }, { status: 404 }),
      ),
    )
    renderLedger()
    expect(await screen.findByRole('alert')).toHaveTextContent("Product '1' was not found.")
  })
})

describe('inventory domain and use cases', () => {
  it('derives signs, links and totals', () => {
    expect(isInbound('SaleCancelIn')).toBe(true)
    expect(isInbound('PurchaseCancelOut')).toBe(false)
    expect(signedQuantity({ movementType: 'AdjustmentOut', quantity: 2 })).toBe('-2')
    expect(referencePath({ referenceType: 'InventoryAdjustment', referenceId: 1 })).toBeNull()
    expect(totalInventoryValue([{ inventoryValue: 0.1 }, { inventoryValue: 0.2 }])).toBe(0.3)
  })

  it('trims the search and omits false filters', async () => {
    const urls: string[] = []
    server.use(
      http.get('*/api/inventory', ({ request }) => {
        urls.push(new URL(request.url).search)
        return HttpResponse.json([])
      }),
    )
    const useCases = makeInventoryUseCases(new HttpInventoryGateway(new HttpClient('http://localhost')))

    await useCases.list()
    await useCases.list({ search: '  ', lowStockOnly: false })
    await useCases.list({ search: ' lap ', lowStockOnly: true })

    expect(urls).toEqual(['', '', '?search=lap&lowStockOnly=true'])
  })
})
