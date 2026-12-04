import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render } from '@testing-library/react'
import type { ReactElement } from 'react'
import { MemoryRouter } from 'react-router-dom'
import { createContainer, type AppDependencies } from '../di/container'
import { DependenciesProvider } from '../di/DependenciesProvider'
import { HttpClient } from '../infrastructure/http/HttpClient'

/** Renders a component with the real providers. Requests go through MSW. */
export function renderWithProviders(
  ui: ReactElement,
  { route = '/', dependencies = createContainer(new HttpClient('http://localhost')) }: { route?: string; dependencies?: AppDependencies } = {},
) {
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  return render(
    <QueryClientProvider client={queryClient}>
      <DependenciesProvider dependencies={dependencies}>
        <MemoryRouter initialEntries={[route]}>{ui}</MemoryRouter>
      </DependenciesProvider>
    </QueryClientProvider>,
  )
}
