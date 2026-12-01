import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/AnointingFormPage')).default })

/**
 * The Anointing of the Sick register (feature 14): the list (`/anointing-sick`), the add (`/add-anointing`) and the edit (`/edit-anointing`); the id of an
 * entry travels in `location.state`. The legacy register had no certificate.
 */
export const anointingRoutes: RouteObject[] = [
  { path: 'anointing-sick', lazy: async () => ({ Component: (await import('../pages/AnointingListPage')).default }) },
  { path: 'add-anointing', lazy: formPage },
  { path: 'edit-anointing', lazy: formPage },
]
