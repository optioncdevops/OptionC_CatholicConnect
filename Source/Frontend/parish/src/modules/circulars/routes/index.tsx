import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/CircularFormPage')).default })

/** The Circulars screens (menu feature Circulars): the list (`/circulars`), the form (`/add-circular`, `/edit-circular`) and the view (`/view-circular`); the id in `location.state`. */
export const circularRoutes: RouteObject[] = [
  { path: 'circulars', lazy: async () => ({ Component: (await import('../pages/CircularListPage')).default }) },
  { path: 'add-circular', lazy: formPage },
  { path: 'edit-circular', lazy: formPage },
  { path: 'view-circular', lazy: async () => ({ Component: (await import('../pages/CircularViewPage')).default }) },
]
