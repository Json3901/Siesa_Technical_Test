import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { HttpResponse, http } from 'msw'
import type { Product } from '../../../domain/catalog/Product'
import { renderWithProviders } from '../../../test/render'
import { server } from '../../../test/server'
import ProductsPage from './ProductsPage'

const makeProduct = (overrides: Partial<Product>): Product => ({
  id: 1,
  sku: 'LAP-1',
  name: 'Laptop',
  salePrice: 1500,
  minStockThreshold: 2,
  isActive: true,
  currentStock: 10,
  averageCost: 1200.1234,
  createdAt: '2026-12-04T10:00:00Z',
  updatedAt: '2026-12-04T10:00:00Z',
  ...overrides,
})

/** In-memory fake of the products API, so the page is exercised end to end through HTTP. */
function useProductsApi(initial: Product[]) {
  let products = [...initial]
  const requests: string[] = []
  server.use(
    http.get('*/api/products', ({ request }) => {
      const url = new URL(request.url)
      requests.push(url.search)
      const search = url.searchParams.get('search')?.toLowerCase()
      const isActive = url.searchParams.get('isActive')
      return HttpResponse.json(
        products.filter(
          (product) =>
            (!search || product.sku.toLowerCase().includes(search) || product.name.toLowerCase().includes(search)) &&
            (isActive === null || String(product.isActive) === isActive),
        ),
      )
    }),
    http.post('*/api/products', async ({ request }) => {
      const body = (await request.json()) as Product
      if (products.some((product) => product.sku === body.sku)) {
        return HttpResponse.json({ title: 'Duplicate SKU', detail: `A product with SKU '${body.sku}' already exists.`, status: 409 }, { status: 409 })
      }
      const created = makeProduct({ ...body, id: products.length + 1, currentStock: 0, averageCost: 0 })
      products = [...products, created]
      return HttpResponse.json(created, { status: 201 })
    }),
    http.put('*/api/products/:id', async ({ request, params }) => {
      const body = (await request.json()) as Partial<Product>
      products = products.map((product) => (product.id === Number(params.id) ? { ...product, ...body } : product))
      return HttpResponse.json(products.find((product) => product.id === Number(params.id)))
    }),
    http.patch('*/api/products/:id/status', async ({ request, params }) => {
      const { isActive } = (await request.json()) as { isActive: boolean }
      products = products.map((product) => (product.id === Number(params.id) ? { ...product, isActive } : product))
      return new HttpResponse(null, { status: 204 })
    }),
  )
  return requests
}

describe('ProductsPage', () => {
  it('lists products with stock, cost and status, highlighting low stock', async () => {
    useProductsApi([makeProduct({}), makeProduct({ id: 2, sku: 'MOU-1', name: 'Mouse', currentStock: 1, isActive: false })])
    renderWithProviders(<ProductsPage />)

    const laptopRow = (await screen.findByText('LAP-1')).closest('tr')!
    expect(within(laptopRow).getByText('1,500.00')).toBeInTheDocument()
    expect(within(laptopRow).getByText('1,200.1234')).toBeInTheDocument()
    expect(within(laptopRow).getByText('10')).toHaveClass('bg-success')
    const mouseRow = screen.getByText('MOU-1').closest('tr')!
    expect(within(mouseRow).getByText('1')).toHaveClass('bg-danger')
    expect(within(mouseRow).getByText('Inactive')).toBeInTheDocument()
  })

  it('filters by text and status', async () => {
    const user = userEvent.setup()
    const requests = useProductsApi([makeProduct({}), makeProduct({ id: 2, sku: 'MOU-1', name: 'Mouse', isActive: false })])
    renderWithProviders(<ProductsPage />)
    await screen.findByText('LAP-1')

    await user.type(screen.getByLabelText('Search products'), 'mou')
    await waitFor(() => expect(screen.queryByText('LAP-1')).not.toBeInTheDocument())
    expect(screen.getByText('MOU-1')).toBeInTheDocument()

    await user.selectOptions(screen.getByLabelText('Status'), 'active')
    expect(await screen.findByText('No products found.')).toBeInTheDocument()
    expect(requests).toContain('?search=mou&isActive=true')
  })

  it('creates a product with a normalized SKU', async () => {
    const user = userEvent.setup()
    useProductsApi([])
    renderWithProviders(<ProductsPage />)
    await screen.findByText('No products found.')

    await user.click(screen.getByRole('button', { name: 'New product' }))
    await user.type(screen.getByLabelText('SKU'), ' kb-01 ')
    await user.type(screen.getByLabelText('Name'), 'Keyboard')
    await user.clear(screen.getByLabelText('Sale price'))
    await user.type(screen.getByLabelText('Sale price'), '45.5')
    await user.click(screen.getByRole('button', { name: 'Save' }))

    expect(await screen.findByText('KB-01')).toBeInTheDocument()
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
  })

  it('shows client validation errors next to the fields', async () => {
    const user = userEvent.setup()
    useProductsApi([])
    renderWithProviders(<ProductsPage />)
    await screen.findByText('No products found.')

    await user.click(screen.getByRole('button', { name: 'New product' }))
    await user.click(screen.getByRole('button', { name: 'Save' }))

    expect(await screen.findByText('SKU is required.')).toBeInTheDocument()
    expect(screen.getByText('Name is required.')).toBeInTheDocument()
    expect(screen.getByText('Validation failed')).toBeInTheDocument()
  })

  it('shows the conflict when the SKU already exists', async () => {
    const user = userEvent.setup()
    useProductsApi([makeProduct({})])
    renderWithProviders(<ProductsPage />)
    await screen.findByText('LAP-1')

    await user.click(screen.getByRole('button', { name: 'New product' }))
    await user.type(screen.getByLabelText('SKU'), 'lap-1')
    await user.type(screen.getByLabelText('Name'), 'Another laptop')
    await user.click(screen.getByRole('button', { name: 'Save' }))

    expect(await screen.findByText('Duplicate SKU')).toBeInTheDocument()
    expect(screen.getByText(/already exists/)).toBeInTheDocument()
  })

  it('edits a product without allowing SKU changes, then cancels a second edit', async () => {
    const user = userEvent.setup()
    useProductsApi([makeProduct({})])
    renderWithProviders(<ProductsPage />)

    await user.click(await screen.findByRole('button', { name: 'Edit LAP-1' }))
    expect(screen.getByLabelText('SKU')).toBeDisabled()
    await user.clear(screen.getByLabelText('Name'))
    await user.type(screen.getByLabelText('Name'), 'Gaming laptop')
    await user.click(screen.getByRole('button', { name: 'Save' }))
    expect(await screen.findByText('Gaming laptop')).toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Edit LAP-1' }))
    await user.click(screen.getByRole('button', { name: 'Cancel' }))
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
  })

  it('deactivates and activates a product', async () => {
    const user = userEvent.setup()
    useProductsApi([makeProduct({})])
    renderWithProviders(<ProductsPage />)

    await user.click(await screen.findByRole('button', { name: 'Deactivate LAP-1' }))
    expect(await screen.findByRole('button', { name: 'Activate LAP-1' })).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Activate LAP-1' }))
    expect(await screen.findByRole('button', { name: 'Deactivate LAP-1' })).toBeInTheDocument()
  })

  it('shows an error when the list cannot be loaded', async () => {
    server.use(http.get('*/api/products', () => HttpResponse.json({ title: 'Server error' }, { status: 500 })))
    renderWithProviders(<ProductsPage />)

    expect(await screen.findByRole('alert')).toHaveTextContent('Server error')
  })
})
