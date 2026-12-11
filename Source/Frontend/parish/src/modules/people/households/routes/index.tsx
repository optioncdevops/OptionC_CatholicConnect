import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/HouseholdFormPage')).default })

/**
 * The Households screens (feature 303, phase 16 step D): the list (`/households`), the add (`/add-household`), the edit (`/edit-household`, the id in
 * `location.state`) and the details with the family and head actions (`/household-details`, the id in `location.state`).
 */
export const householdRoutes: RouteObject[] = [
  { path: 'households', lazy: async () => ({ Component: (await import('../pages/HouseholdListPage')).default }) },
  { path: 'add-household', lazy: formPage },
  { path: 'edit-household', lazy: formPage },
  { path: 'household-details', lazy: async () => ({ Component: (await import('../pages/HouseholdDetailsPage')).default }) },
]
