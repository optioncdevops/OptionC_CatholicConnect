import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/ConfirmationFormPage')).default })

/**
 * The Confirmation register (feature 11): the list (`/confirmation`), the add (`/add-confirmation`), the edit (`/edit-confirmation`) and the certificate print page
 * (`/confirmation-certificate`); the id of an entry travels in `location.state`.
 */
export const confirmationRoutes: RouteObject[] = [
  { path: 'confirmation', lazy: async () => ({ Component: (await import('../pages/ConfirmationListPage')).default }) },
  { path: 'add-confirmation', lazy: formPage },
  { path: 'edit-confirmation', lazy: formPage },
  { path: 'confirmation-certificate', lazy: async () => ({ Component: (await import('../pages/ConfirmationCertificatePage')).default }) },
]
