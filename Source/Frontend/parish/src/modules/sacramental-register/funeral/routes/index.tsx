import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/FuneralFormPage')).default })

/**
 * The Bereavement and Funerals register (feature 15): the list (`/funerals`), the add (`/add-funeral`), the edit (`/edit-funeral`) and the certificate print page
 * (`/funeral-certificate`); the id of an entry travels in `location.state`.
 */
export const funeralRoutes: RouteObject[] = [
  { path: 'funerals', lazy: async () => ({ Component: (await import('../pages/FuneralListPage')).default }) },
  { path: 'add-funeral', lazy: formPage },
  { path: 'edit-funeral', lazy: formPage },
  { path: 'funeral-certificate', lazy: async () => ({ Component: (await import('../pages/FuneralCertificatePage')).default }) },
]
