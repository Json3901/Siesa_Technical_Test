import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { HttpResponse, http } from 'msw'
import type { Partner, PartnerKind } from '../../../domain/catalog/Partner'
import { renderWithProviders } from '../../../test/render'
import { server } from '../../../test/server'
import CustomersPage from './CustomersPage'
import SuppliersPage from './SuppliersPage'

const makePartner = (overrides: Partial<Partner>): Partner => ({
  id: 1,
  name: 'ACME Corp',
  taxId: '900123',
  email: 'sales@acme.test',
  phone: null,
  isActive: true,
  createdAt: '2026-12-04T10:00:00Z',
  updatedAt: '2026-12-04T10:00:00Z',
  ...overrides,
})

/** In-memory fake of /api/{kind}. */
function usePartnersApi(kind: PartnerKind, initial: Partner[]) {
  let partners = [...initial]
  server.use(
    http.get(`*/api/${kind}`, ({ request }) => {
      const url = new URL(request.url)
      const search = url.searchParams.get('search')?.toLowerCase()
      const isActive = url.searchParams.get('isActive')
      return HttpResponse.json(
        partners.filter(
          (partner) =>
            (!search || partner.name.toLowerCase().includes(search)) && (isActive === null || String(partner.isActive) === isActive),
        ),
      )
    }),
    http.post(`*/api/${kind}`, async ({ request }) => {
      const created = makePartner({ ...((await request.json()) as Partial<Partner>), id: partners.length + 1 })
      partners = [...partners, created]
      return HttpResponse.json(created, { status: 201 })
    }),
    http.put(`*/api/${kind}/:id`, async ({ request, params }) => {
      const body = (await request.json()) as Partial<Partner>
      partners = partners.map((partner) => (partner.id === Number(params.id) ? { ...partner, ...body } : partner))
      return HttpResponse.json(partners.find((partner) => partner.id === Number(params.id)))
    }),
    http.patch(`*/api/${kind}/:id/status`, async ({ request, params }) => {
      const { isActive } = (await request.json()) as { isActive: boolean }
      partners = partners.map((partner) => (partner.id === Number(params.id) ? { ...partner, isActive } : partner))
      return new HttpResponse(null, { status: 204 })
    }),
  )
}

describe('PartnersPage', () => {
  it('lists suppliers with dashes for missing fields and filters them', async () => {
    const user = userEvent.setup()
    usePartnersApi('suppliers', [makePartner({}), makePartner({ id: 2, name: 'Globex', isActive: false, email: null })])
    renderWithProviders(<SuppliersPage />)

    expect(await screen.findByText('Suppliers')).toBeInTheDocument()
    const globexRow = (await screen.findByText('Globex')).closest('tr')!
    expect(within(globexRow).getAllByText('—')).toHaveLength(2)
    expect(within(globexRow).getByText('Inactive')).toBeInTheDocument()

    await user.selectOptions(screen.getByLabelText('Status'), 'active')
    await waitFor(() => expect(screen.queryByText('Globex')).not.toBeInTheDocument())

    await user.type(screen.getByLabelText('Search suppliers'), 'zzz')
    expect(await screen.findByText('No suppliers found.')).toBeInTheDocument()
  })

  it('creates a customer and validates the name first', async () => {
    const user = userEvent.setup()
    usePartnersApi('customers', [])
    renderWithProviders(<CustomersPage />)
    await screen.findByText('No customers found.')

    await user.click(screen.getByRole('button', { name: 'New customer' }))
    expect(screen.getByText('New customer', { selector: '.modal-title' })).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Save' }))
    expect(await screen.findByText('Name is required.')).toBeInTheDocument()

    await user.type(screen.getByLabelText('Name'), 'Jane Doe')
    await user.type(screen.getByLabelText('Email'), 'jane@example.com')
    await user.click(screen.getByRole('button', { name: 'Save' }))

    expect(await screen.findByText('Jane Doe')).toBeInTheDocument()
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
  })

  it('edits, deactivates and reactivates a supplier', async () => {
    const user = userEvent.setup()
    usePartnersApi('suppliers', [makePartner({})])
    renderWithProviders(<SuppliersPage />)

    await user.click(await screen.findByRole('button', { name: 'Edit ACME Corp' }))
    expect(screen.getByLabelText('Tax id')).toHaveValue('900123')
    await user.clear(screen.getByLabelText('Name'))
    await user.type(screen.getByLabelText('Name'), 'ACME Inc')
    await user.click(screen.getByRole('button', { name: 'Save' }))
    expect(await screen.findByText('ACME Inc')).toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Deactivate ACME Inc' }))
    await user.click(await screen.findByRole('button', { name: 'Activate ACME Inc' }))
    expect(await screen.findByRole('button', { name: 'Deactivate ACME Inc' })).toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Edit ACME Inc' }))
    await user.click(screen.getByRole('button', { name: 'Cancel' }))
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
  })
})
