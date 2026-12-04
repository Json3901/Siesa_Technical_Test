import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { HttpResponse, http } from 'msw'
import { renderWithProviders } from '../../../test/render'
import { makePartner, makeProduct, useCatalogApi } from '../../../test/fixtures'
import { server } from '../../../test/server'
import NewPurchasePage from './NewPurchasePage'

describe('NewPurchasePage', () => {
  beforeEach(() =>
    useCatalogApi({
      products: [makeProduct({ id: 1, sku: 'LAP-1' }), makeProduct({ id: 2, sku: 'MOU-1', name: 'Mouse' })],
      suppliers: [makePartner({ id: 5, name: 'ACME Corp' })],
    }),
  )

  it('confirms a purchase with several lines and shows its number', async () => {
    const user = userEvent.setup()
    let body: unknown
    server.use(
      http.post('*/api/purchases', async ({ request }) => {
        body = await request.json()
        return HttpResponse.json({ id: 4, number: 'PUR-000004', totalAmount: 1450, lines: [] }, { status: 201 })
      }),
    )
    renderWithProviders(<NewPurchasePage />)

    await screen.findByRole('option', { name: 'ACME Corp' })
    await user.selectOptions(screen.getByLabelText('Supplier'), 'ACME Corp')
    await user.selectOptions(screen.getByLabelText('Product of line 1'), '1')
    await user.clear(screen.getByLabelText('Quantity of line 1'))
    await user.type(screen.getByLabelText('Quantity of line 1'), '10')
    await user.type(screen.getByLabelText('Unit cost of line 1'), '140')
    await user.click(screen.getByRole('button', { name: 'Add line' }))
    await user.selectOptions(screen.getByLabelText('Product of line 2'), '2')
    await user.type(screen.getByLabelText('Unit cost of line 2'), '50')
    expect(screen.getByTestId('document-total')).toHaveTextContent('1,450.00')

    await user.click(screen.getByRole('button', { name: 'Confirm purchase' }))

    expect(await screen.findByText('PUR-000004')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'View purchase' })).toHaveAttribute('href', '/purchases/4')
    expect(body).toEqual({
      supplierId: 5,
      lines: [
        { productId: 1, quantity: 10, unitCost: 140 },
        { productId: 2, quantity: 1, unitCost: 50 },
      ],
    })
    // The form is reset for the next purchase.
    expect(screen.getByLabelText('Supplier')).toHaveValue('')
  })

  it('shows client validation per line and repeated products', async () => {
    const user = userEvent.setup()
    renderWithProviders(<NewPurchasePage />)
    await screen.findByText('ACME Corp')

    await user.selectOptions(screen.getByLabelText('Product of line 1'), '1')
    await user.click(screen.getByRole('button', { name: 'Add line' }))
    await user.selectOptions(screen.getByLabelText('Product of line 2'), '1')
    await user.type(screen.getByLabelText('Unit cost of line 2'), '1.234')
    await user.click(screen.getByRole('button', { name: 'Confirm purchase' }))

    expect(await screen.findByText('Supplier is required.')).toBeInTheDocument()
    expect(screen.getByText("Product '1' appears more than once in the purchase.")).toBeInTheDocument()
    expect(screen.getAllByText('Unit cost must be a number ≥ 0 with at most 2 decimals.')).toHaveLength(2)
  })

  it('removes lines but always keeps one', async () => {
    const user = userEvent.setup()
    renderWithProviders(<NewPurchasePage />)
    await screen.findByText('ACME Corp')

    expect(screen.getByRole('button', { name: 'Remove line 1' })).toBeDisabled()
    await user.click(screen.getByRole('button', { name: 'Add line' }))
    await user.click(screen.getByRole('button', { name: 'Remove line 2' }))
    await user.selectOptions(screen.getByLabelText('Product of line 1'), '')

    expect(screen.queryByLabelText('Product of line 2')).not.toBeInTheDocument()
  })

  it('shows the business error returned by the API', async () => {
    const user = userEvent.setup()
    server.use(
      http.post('*/api/purchases', () =>
        HttpResponse.json({ title: 'Inactive product', detail: "Product 'LAP-1' is inactive.", status: 422 }, { status: 422 }),
      ),
    )
    renderWithProviders(<NewPurchasePage />)

    await screen.findByRole('option', { name: 'ACME Corp' })
    await user.selectOptions(screen.getByLabelText('Supplier'), 'ACME Corp')
    await user.selectOptions(screen.getByLabelText('Product of line 1'), '1')
    await user.type(screen.getByLabelText('Unit cost of line 1'), '1')
    await user.click(screen.getByRole('button', { name: 'Confirm purchase' }))

    await waitFor(() => expect(screen.getByRole('alert')).toHaveTextContent("Product 'LAP-1' is inactive."))
  })
})
