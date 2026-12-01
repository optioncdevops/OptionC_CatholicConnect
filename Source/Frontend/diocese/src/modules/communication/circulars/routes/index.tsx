import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/CircularFormPage')).default })

/**
 * The Circulars screens (menu feature Circulars): the list (`/circulars`), the form (`/add-circular`, `/edit-circular`), the view (`/view-circular`) and the
 * acknowledgment report of one circular (`/circular-acknowledgments`); the id in `location.state`.
 */
export const circularRoutes: RouteObject[] = [
  { path: 'circulars', lazy: async () => ({ Component: (await import('../pages/CircularListPage')).default }) },
  { path: 'add-circular', lazy: formPage },
  { path: 'edit-circular', lazy: formPage },
  { path: 'view-circular', lazy: async () => ({ Component: (await import('../pages/CircularViewPage')).default }) },
  { path: 'circular-acknowledgments', lazy: async () => ({ Component: (await import('../pages/CircularAcknowledgmentReportPage')).default }) },
]
