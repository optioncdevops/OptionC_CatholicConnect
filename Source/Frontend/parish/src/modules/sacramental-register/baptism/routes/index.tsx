import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/BaptismFormPage')).default })

/**
 * The Baptism register (feature 9): the list (`/baptism`), the add (`/add-baptism`), the edit (`/edit-baptism`) and the certificate print page
 * (`/baptism-certificate`); the id of an entry travels in `location.state`.
 */
export const baptismRoutes: RouteObject[] = [
  { path: 'baptism', lazy: async () => ({ Component: (await import('../pages/BaptismListPage')).default }) },
  { path: 'add-baptism', lazy: formPage },
  { path: 'edit-baptism', lazy: formPage },
  { path: 'baptism-certificate', lazy: async () => ({ Component: (await import('../pages/BaptismCertificatePage')).default }) },
]
