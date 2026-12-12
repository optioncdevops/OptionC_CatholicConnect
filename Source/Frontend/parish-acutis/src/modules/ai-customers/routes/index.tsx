import type { RouteObject } from 'react-router-dom'

const form = async () => ({ Component: (await import('../pages/AICustomerFormPage')).default })

/** The AI customer screens (menu "AI Customers", feature 20 of the AI Integration group): the list, the add and edit form (the id in `location.state`) and the users of one customer (the id in `location.state`). */
export const aiCustomerRoutes: RouteObject[] = [
  { path: 'ai-customers', lazy: async () => ({ Component: (await import('../pages/AICustomerListPage')).default }) },
  { path: 'add-ai-customer', lazy: form },
  { path: 'edit-ai-customer', lazy: form },
  { path: 'ai-customer-users', lazy: async () => ({ Component: (await import('../pages/AICustomerUsersPage')).default }) },
]
