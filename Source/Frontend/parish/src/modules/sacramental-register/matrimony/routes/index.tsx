import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/MatrimonyFormPage')).default })

/**
 * The Matrimony register (feature 12): the list (`/matrimony`), the add (`/add-matrimony`), the edit (`/edit-matrimony`) and the certificate print page
 * (`/matrimony-certificate`); the id of an entry travels in `location.state`.
 */
export const matrimonyRoutes: RouteObject[] = [
  { path: 'matrimony', lazy: async () => ({ Component: (await import('../pages/MatrimonyListPage')).default }) },
  { path: 'add-matrimony', lazy: formPage },
  { path: 'edit-matrimony', lazy: formPage },
  { path: 'matrimony-certificate', lazy: async () => ({ Component: (await import('../pages/MatrimonyCertificatePage')).default }) },
]
