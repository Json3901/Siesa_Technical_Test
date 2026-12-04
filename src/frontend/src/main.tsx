import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { QueryClient } from '@tanstack/react-query'
import { App } from './App'
import { createContainer } from './di/container'
import './presentation/styles/style.scss'

const queryClient = new QueryClient({ defaultOptions: { queries: { retry: 1, refetchOnWindowFocus: false } } })

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App dependencies={createContainer()} queryClient={queryClient} />
  </StrictMode>,
)
