import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { BrowserRouter } from 'react-router-dom'
import type { AppDependencies } from './di/container'
import { DependenciesProvider } from './di/DependenciesProvider'
import { DefaultLayout } from './presentation/layout/DefaultLayout'

export function App({ dependencies, queryClient }: { dependencies: AppDependencies; queryClient: QueryClient }) {
  return (
    <QueryClientProvider client={queryClient}>
      <DependenciesProvider dependencies={dependencies}>
        <BrowserRouter>
          <DefaultLayout />
        </BrowserRouter>
      </DependenciesProvider>
    </QueryClientProvider>
  )
}
