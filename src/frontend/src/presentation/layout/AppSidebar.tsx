// Adapted from CoreUI Free React Admin Template v5.7.0 (MIT): AppSidebar + AppSidebarNav, typed and without Redux.
import { CCloseButton, CNavItem, CNavLink, CSidebar, CSidebarBrand, CSidebarFooter, CSidebarHeader, CSidebarNav, CSidebarToggler } from '@coreui/react'
import CIcon from '@coreui/icons-react'
import { NavLink } from 'react-router-dom'
import SimpleBar from 'simplebar-react'
import 'simplebar-react/dist/simplebar.min.css'
import { useLayout } from './layoutContext'
import { sidebarRoutes } from './navigation'

export function AppSidebar() {
  const { sidebarVisible, sidebarNarrow, setSidebarVisible, toggleNarrow } = useLayout()

  return (
    <CSidebar
      className="border-end"
      colorScheme="dark"
      position="fixed"
      unfoldable={sidebarNarrow}
      visible={sidebarVisible}
      onVisibleChange={setSidebarVisible}
    >
      <CSidebarHeader className="border-bottom">
        <CSidebarBrand as={NavLink} to="/" className="text-decoration-none fw-semibold fs-5">
          <span className="sidebar-brand-full">Siesa Business</span>
          <span className="sidebar-brand-narrow">SB</span>
        </CSidebarBrand>
        <CCloseButton className="d-lg-none" dark aria-label="Close sidebar" onClick={() => setSidebarVisible(false)} />
      </CSidebarHeader>
      <CSidebarNav as={SimpleBar}>
        {sidebarRoutes.map((route) => (
          <CNavItem key={route.path}>
            <CNavLink as={NavLink} to={route.path} end>
              <CIcon customClassName="nav-icon" icon={route.icon} />
              {route.name}
            </CNavLink>
          </CNavItem>
        ))}
      </CSidebarNav>
      <CSidebarFooter className="border-top d-none d-lg-flex">
        <CSidebarToggler aria-label="Toggle narrow sidebar" onClick={toggleNarrow} />
      </CSidebarFooter>
    </CSidebar>
  )
}
