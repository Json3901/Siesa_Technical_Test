import { screen } from '@testing-library/react'
import { HttpResponse, http } from 'msw'
import { server } from '../../../test/server'
import { renderWithProviders } from '../../../test/render'
import DashboardPage from './DashboardPage'

describe('DashboardPage', () => {
  it('shows a healthy system status', async () => {
    renderWithProviders(<DashboardPage />)

    expect(screen.getByRole('status', { name: 'Checking system status' })).toBeInTheDocument()
    expect(await screen.findByText('Healthy')).toHaveClass('bg-success')
  })

  it('shows an unhealthy status in red', async () => {
    server.use(http.get('*/api/health', () => HttpResponse.text('Unhealthy', { status: 503 })))

    renderWithProviders(<DashboardPage />)

    expect(await screen.findByText('Unhealthy')).toHaveClass('bg-danger')
  })

  it('shows an alert when the API cannot be reached', async () => {
    server.use(http.get('*/api/health', () => HttpResponse.error()))

    renderWithProviders(<DashboardPage />)

    expect(await screen.findByRole('alert')).toHaveTextContent('Cannot reach the API')
  })
})
