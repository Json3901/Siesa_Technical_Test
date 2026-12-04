// Adapted from CoreUI Free React Admin Template v5.7.0 (MIT): header with sidebar toggler and color-mode switcher.
import {
  CBreadcrumb,
  CBreadcrumbItem,
  CContainer,
  CDropdown,
  CDropdownItem,
  CDropdownMenu,
  CDropdownToggle,
  CHeader,
  CHeaderNav,
  CHeaderToggler,
  useColorModes,
} from '@coreui/react'
import CIcon from '@coreui/icons-react'
import { cilContrast, cilMenu, cilMoon, cilSun } from '@coreui/icons'
import { useLocation } from 'react-router-dom'
import { useLayout } from './layoutContext'
import { findRouteName } from './navigation'

const COLOR_MODES = [
  { mode: 'light', label: 'Light', icon: cilSun },
  { mode: 'dark', label: 'Dark', icon: cilMoon },
  { mode: 'auto', label: 'Auto', icon: cilContrast },
] as const

export function AppHeader() {
  const { toggleSidebar } = useLayout()
  const { colorMode, setColorMode } = useColorModes('siesa-business-theme')
  const { pathname } = useLocation()
  const current = COLOR_MODES.find((option) => option.mode === colorMode) ?? COLOR_MODES[0]

  return (
    <CHeader position="sticky" className="mb-4 p-0">
      <CContainer className="border-bottom px-4" fluid>
        <CHeaderToggler aria-label="Toggle sidebar" onClick={toggleSidebar} style={{ marginInlineStart: '-14px' }}>
          <CIcon icon={cilMenu} size="lg" />
        </CHeaderToggler>
        <CHeaderNav className="ms-auto">
          <CDropdown variant="nav-item" placement="bottom-end">
            <CDropdownToggle caret={false} aria-label="Color mode">
              <CIcon icon={current.icon} size="lg" />
            </CDropdownToggle>
            <CDropdownMenu>
              {COLOR_MODES.map((option) => (
                <CDropdownItem
                  key={option.mode}
                  active={colorMode === option.mode}
                  className="d-flex align-items-center"
                  as="button"
                  type="button"
                  onClick={() => setColorMode(option.mode)}
                >
                  <CIcon className="me-2" icon={option.icon} size="lg" /> {option.label}
                </CDropdownItem>
              ))}
            </CDropdownMenu>
          </CDropdown>
        </CHeaderNav>
      </CContainer>
      <CContainer className="px-4" fluid>
        <CBreadcrumb className="my-0">
          <CBreadcrumbItem href="/">Home</CBreadcrumbItem>
          {findRouteName(pathname) && <CBreadcrumbItem active>{findRouteName(pathname)}</CBreadcrumbItem>}
        </CBreadcrumb>
      </CContainer>
    </CHeader>
  )
}
