import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/EucharistFormPage')).default })

/**
 * The Holy Eucharist register (feature 10): the list (`/eucharist`), the add (`/add-eucharist`), the edit (`/edit-eucharist`) and the certificate print page
 * (`/eucharist-certificate`); the id of an entry travels in `location.state`.
 */
export const eucharistRoutes: RouteObject[] = [
  { path: 'eucharist', lazy: async () => ({ Component: (await import('../pages/EucharistListPage')).default }) },
  { path: 'add-eucharist', lazy: formPage },
  { path: 'edit-eucharist', lazy: formPage },
  { path: 'eucharist-certificate', lazy: async () => ({ Component: (await import('../pages/EucharistCertificatePage')).default }) },
]
