import { createContext, useContext } from 'react'

export interface LayoutState {
  sidebarVisible: boolean
  sidebarNarrow: boolean
  setSidebarVisible: (visible: boolean) => void
  toggleSidebar: () => void
  toggleNarrow: () => void
}

export const LayoutContext = createContext<LayoutState | null>(null)

export function useLayout(): LayoutState {
  const state = useContext(LayoutContext)
  if (!state) {
    throw new Error('useLayout must be used inside <LayoutProvider>.')
  }
  return state
}
