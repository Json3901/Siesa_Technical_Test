import { cilBasket, cilCart, cilChartLine, cilDescription, cilList, cilPeople, cilSpeedometer, cilTags, cilTruck } from '@coreui/icons'
import type { ReactNode } from 'react'
import { lazy, type ComponentType, type LazyExoticComponent } from 'react'
import { matchPath } from 'react-router-dom'

export interface AppRoute {
  path: string
  name: string
  icon: string[]
  element: LazyExoticComponent<ComponentType> | ComponentType
  /** Detail and creation screens are reached from their list page, never from the sidebar. */
  hidden?: boolean
}

/**
 * Single source of truth for routes and sidebar entries.
 * Each business module adds its pages here as its user stories are implemented.
 */
export const appRoutes: AppRoute[] = [
  {
    path: '/dashboard',
    name: 'Dashboard',
    icon: cilSpeedometer,
    element: lazy(() => import('../pages/dashboard/DashboardPage')),
  },
  {
    path: '/products',
    name: 'Products',
    icon: cilTags,
    element: lazy(() => import('../pages/products/ProductsPage')),
  },
  {
    path: '/inventory',
    name: 'Inventory',
    icon: cilChartLine,
    element: lazy(() => import('../pages/inventory/InventoryPage')),
  },
  {
    path: '/products/:id/movements',
    name: 'Stock ledger',
    icon: cilList,
    element: lazy(() => import('../pages/inventory/StockMovementsPage')),
    hidden: true,
  },
  {
    path: '/suppliers',
    name: 'Suppliers',
    icon: cilTruck,
    element: lazy(() => import('../pages/partners/SuppliersPage')),
  },
  {
    path: '/customers',
    name: 'Customers',
    icon: cilPeople,
    element: lazy(() => import('../pages/partners/CustomersPage')),
  },
  {
    path: '/purchases',
    name: 'Purchases',
    icon: cilDescription,
    element: lazy(() => import('../pages/purchases/PurchasesPage')),
  },
  {
    path: '/purchases/new',
    name: 'New purchase',
    icon: cilBasket,
    element: lazy(() => import('../pages/purchases/NewPurchasePage')),
    hidden: true,
  },
  {
    path: '/purchases/:id',
    name: 'Purchase detail',
    icon: cilDescription,
    element: lazy(() => import('../pages/purchases/PurchaseDetailPage')),
    hidden: true,
  },
  {
    path: '/sales',
    name: 'Sales',
    icon: cilDescription,
    element: lazy(() => import('../pages/sales/SalesPage')),
  },
  {
    path: '/sales/new',
    name: 'New sale',
    icon: cilCart,
    element: lazy(() => import('../pages/sales/NewSalePage')),
    hidden: true,
  },
  {
    path: '/sales/:id',
    name: 'Sale detail',
    icon: cilDescription,
    element: lazy(() => import('../pages/sales/SaleDetailPage')),
    hidden: true,
  },
]

export const sidebarRoutes: AppRoute[] = appRoutes.filter((route) => !route.hidden)

/** Breadcrumb name of the current page. Static paths win over parameterized ones (`/sales/new` vs `/sales/:id`). */
export const findRouteName = (pathname: string): ReactNode =>
  (appRoutes.find((route) => route.path === pathname) ?? appRoutes.find((route) => matchPath(route.path, pathname)))?.name ?? null
