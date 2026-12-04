import { cilBasket, cilCart, cilPeople, cilSpeedometer, cilTags, cilTruck } from '@coreui/icons'
import type { ReactNode } from 'react'
import { lazy, type ComponentType, type LazyExoticComponent } from 'react'

export interface AppRoute {
  path: string
  name: string
  icon: string[]
  element: LazyExoticComponent<ComponentType> | ComponentType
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
    path: '/purchases/new',
    name: 'New purchase',
    icon: cilBasket,
    element: lazy(() => import('../pages/purchases/NewPurchasePage')),
  },
  {
    path: '/sales/new',
    name: 'New sale',
    icon: cilCart,
    element: lazy(() => import('../pages/sales/NewSalePage')),
  },
]

export const findRouteName = (pathname: string): ReactNode =>
  appRoutes.find((route) => route.path === pathname)?.name ?? null
