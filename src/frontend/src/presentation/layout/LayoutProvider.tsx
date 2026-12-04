import { useMemo, useState, type ReactNode } from 'react'
import { LayoutContext, type LayoutState } from './layoutContext'

/**
 * UI-only layout state (sidebar visibility and narrow mode).
 * Replaces the Redux store of the CoreUI template: a context is enough for two flags.
 */
export function LayoutProvider({ children }: { children: ReactNode }) {
  const [sidebarVisible, setSidebarVisible] = useState(true)
  const [sidebarNarrow, setSidebarNarrow] = useState(false)

  const value = useMemo<LayoutState>(
    () => ({
      sidebarVisible,
      sidebarNarrow,
      setSidebarVisible,
      toggleSidebar: () => setSidebarVisible((visible) => !visible),
      toggleNarrow: () => setSidebarNarrow((narrow) => !narrow),
    }),
    [sidebarVisible, sidebarNarrow],
  )

  return <LayoutContext.Provider value={value}>{children}</LayoutContext.Provider>
}
