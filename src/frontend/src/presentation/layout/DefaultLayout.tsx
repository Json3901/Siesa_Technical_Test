// Adapted from CoreUI Free React Admin Template v5.7.0 (MIT): DefaultLayout + AppContent + AppFooter.
import { Suspense } from 'react'
import { CContainer, CFooter, CSpinner } from '@coreui/react'
import { Navigate, Route, Routes } from 'react-router-dom'
import { AppHeader } from './AppHeader'
import { AppSidebar } from './AppSidebar'
import { LayoutProvider } from './LayoutProvider'
import { appRoutes } from './navigation'

export function DefaultLayout() {
  return (
    <LayoutProvider>
      <AppSidebar />
      <div className="wrapper d-flex flex-column min-vh-100">
        <AppHeader />
        <div className="body flex-grow-1">
          <CContainer className="px-4" lg>
            <Suspense fallback={<CSpinner color="primary" role="status" />}>
              <Routes>
                {appRoutes.map(({ path, element: Page }) => (
                  <Route key={path} path={path} element={<Page />} />
                ))}
                <Route path="*" element={<Navigate to="/dashboard" replace />} />
              </Routes>
            </Suspense>
          </CContainer>
        </div>
        <CFooter className="px-4">
          <span>Siesa Business · Inventory, Purchases &amp; Sales</span>
          <span className="ms-auto text-body-secondary small">UI based on CoreUI (MIT)</span>
        </CFooter>
      </div>
    </LayoutProvider>
  )
}
