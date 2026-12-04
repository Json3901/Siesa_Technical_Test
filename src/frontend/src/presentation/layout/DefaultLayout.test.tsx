import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { QueryClient } from '@tanstack/react-query'
import type { ReactNode } from 'react'
import { App } from '../../App'
import { createContainer } from '../../di/container'
import { useDependencies } from '../../di/dependenciesContext'
import { HttpClient } from '../../infrastructure/http/HttpClient'
import { renderWithProviders } from '../../test/render'
import { DefaultLayout } from './DefaultLayout'
import { useLayout } from './layoutContext'
import { LayoutProvider } from './LayoutProvider'
import { findRouteName, sidebarRoutes } from './navigation'

describe('DefaultLayout', () => {
  it('redirects unknown routes to the dashboard and shows it in the breadcrumb', async () => {
    renderWithProviders(<DefaultLayout />, { route: '/unknown' })

    expect(await screen.findByText('System status')).toBeInTheDocument()
    expect(screen.getAllByText('Dashboard').length).toBeGreaterThan(0)
    expect(screen.getByRole('link', { name: /Dashboard/ })).toHaveAttribute('href', '/dashboard')
  })

  it('toggles the sidebar, its narrow mode and the color mode', async () => {
    const user = userEvent.setup()
    renderWithProviders(<DefaultLayout />, { route: '/dashboard' })
    await screen.findByText('System status')

    await user.click(screen.getByRole('button', { name: 'Toggle sidebar' }))
    await user.click(screen.getByRole('button', { name: 'Toggle narrow sidebar' }))
    await user.click(screen.getByRole('button', { name: 'Close sidebar' }))
    await user.click(screen.getByRole('button', { name: 'Color mode' }))
    await user.click(screen.getByRole('button', { name: /Dark/ }))

    await waitFor(() => expect(document.documentElement).toHaveAttribute('data-coreui-theme', 'dark'))
  })

  it('renders the whole application with its providers', async () => {
    render(<App dependencies={createContainer(new HttpClient('http://localhost'))} queryClient={new QueryClient()} />)

    expect(await screen.findByText('Healthy')).toBeInTheDocument()
  })
})

describe('navigation', () => {
  it('finds the name of a known route and null otherwise', () => {
    expect(findRouteName('/dashboard')).toBe('Dashboard')
    expect(findRouteName('/nope')).toBeNull()
    expect(findRouteName('/sales/new')).toBe('New sale')
    expect(findRouteName('/sales/12')).toBe('Sale detail')
    expect(findRouteName('/products/3/movements')).toBe('Stock ledger')
  })

  it('keeps detail and creation screens out of the sidebar', () => {
    const paths = sidebarRoutes.map((route) => route.path)
    for (const hidden of ['/purchases/new', '/purchases/:id', '/sales/new', '/sales/:id']) expect(paths).not.toContain(hidden)
    expect(paths).toEqual(expect.arrayContaining(['/inventory', '/purchases', '/sales']))
  })
})

describe('context guards', () => {
  const Probe = ({ hook }: { hook: () => unknown }): ReactNode => {
    hook()
    return null
  }

  it('throws when hooks are used outside their providers', () => {
    const silence = vi.spyOn(console, 'error').mockImplementation(() => {})
    expect(() => render(<Probe hook={useLayout} />)).toThrow('useLayout must be used inside <LayoutProvider>.')
    expect(() => render(<Probe hook={useDependencies} />)).toThrow('useDependencies must be used inside <DependenciesProvider>.')
    expect(() => render(<LayoutProvider><Probe hook={useLayout} /></LayoutProvider>)).not.toThrow()
    silence.mockRestore()
  })
})
