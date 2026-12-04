import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { HttpResponse, http } from 'msw'
import { renderWithProviders } from '../../../test/render'
import { makePartner, makeProduct, useCatalogApi } from '../../../test/fixtures'
import { server } from '../../../test/server'
import NewSalePage from './NewSalePage'

describe('NewSalePage', () => {
  beforeEach(() =>
    useCatalogApi({
      products: [makeProduct({ id: 1, sku: 'LAP-1', salePrice: 200 }), makeProduct({ id: 2, sku: 'MOU-1', name: 'Mouse', salePrice: 0.335 })],
      customers: [makePartner({ id: 8, name: 'Jane Doe' })],
    }),
  )

  it('confirms a sale using catalog prices and shows its number', async () => {
    const user = userEvent.setup()
    let body: unknown
    server.use(
      http.post('*/api/sales', async ({ request }) => {
        body = await request.json()
        return HttpResponse.json({ id: 3, number: 'SAL-000003', totalAmount: 601.01, lines: [] }, { status: 201 })
      }),
    )
    renderWithProviders(<NewSalePage />)

    await screen.findByRole('option', { name: 'Jane Doe' })
    await user.selectOptions(screen.getByLabelText('Customer'), 'Jane Doe')
    await user.selectOptions(screen.getByLabelText('Product of line 1'), '1')
    await user.clear(screen.getByLabelText('Quantity of line 1'))
    await user.type(screen.getByLabelText('Quantity of line 1'), '3')
    await user.click(screen.getByRole('button', { name: 'Add line' }))
    await user.selectOptions(screen.getByLabelText('Product of line 2'), '2')
    await user.clear(screen.getByLabelText('Quantity of line 2'))
    await user.type(screen.getByLabelText('Quantity of line 2'), '3')
    expect(screen.getByLabelText('Unit price of line 1')).toHaveTextContent('200.00')
    expect(screen.getByTestId('document-total')).toHaveTextContent('601.01')

    await user.click(screen.getByRole('button', { name: 'Confirm sale' }))

    expect(await screen.findByText('SAL-000003')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'View sale' })).toHaveAttribute('href', '/sales/3')
    expect(body).toEqual({ customerId: 8, lines: [{ productId: 1, quantity: 3 }, { productId: 2, quantity: 3 }] })
    expect(screen.getByLabelText('Customer')).toHaveValue('')
  })

  it('shows client validation and repeated products', async () => {
    const user = userEvent.setup()
    renderWithProviders(<NewSalePage />)
    await screen.findByText('Jane Doe')

    await user.selectOptions(screen.getByLabelText('Product of line 1'), '1')
    await user.click(screen.getByRole('button', { name: 'Add line' }))
    await user.selectOptions(screen.getByLabelText('Product of line 2'), '1')
    await user.click(screen.getByRole('button', { name: 'Confirm sale' }))

    expect(await screen.findByText('Customer is required.')).toBeInTheDocument()
    expect(screen.getByText("Product '1' appears more than once in the sale.")).toBeInTheDocument()
    expect(screen.getByLabelText('Unit price of line 2')).toHaveTextContent('200.00')
  })

  it('shows the insufficient stock conflict returned by the API (HU-08.2)', async () => {
    const user = userEvent.setup()
    server.use(
      http.post('*/api/sales', () =>
        HttpResponse.json(
          { title: 'Insufficient stock', detail: "Insufficient stock for product 'LAP-1' (available 2, requested 5).", status: 409 },
          { status: 409 },
        ),
      ),
    )
    renderWithProviders(<NewSalePage />)

    await screen.findByRole('option', { name: 'Jane Doe' })
    await user.selectOptions(screen.getByLabelText('Customer'), 'Jane Doe')
    await user.selectOptions(screen.getByLabelText('Product of line 1'), '1')
    await user.click(screen.getByRole('button', { name: 'Confirm sale' }))

    await waitFor(() => expect(screen.getByRole('alert')).toHaveTextContent("Insufficient stock for product 'LAP-1'"))
  })
})
