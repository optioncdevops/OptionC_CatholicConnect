import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/ConnectCardFormPage')).default })

/** The Connect Cards screens (menu feature 18): the list, the form (`/add-connect-card`, `/edit-connect-card`) and the view (`/connect-card`); the id in `location.state`. */
export const connectCardRoutes: RouteObject[] = [
  { path: 'connect-cards', lazy: async () => ({ Component: (await import('../pages/ConnectCardListPage')).default }) },
  { path: 'add-connect-card', lazy: formPage },
  { path: 'edit-connect-card', lazy: formPage },
  { path: 'connect-card', lazy: async () => ({ Component: (await import('../pages/ConnectCardViewPage')).default }) },
]