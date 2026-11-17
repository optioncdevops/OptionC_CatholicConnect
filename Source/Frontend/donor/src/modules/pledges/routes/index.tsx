import type { RouteObject } from 'react-router-dom'

/**
 * The pledge screens of an Admin (inside the layout): Pledges (menu path `/pledges`) and Confirm Donation (`/pledges/confirm`, not in the menu;
 * the donor, event and donor type in `location.state`).
 */
export const pledgeRoutes: RouteObject[] = [
  { path: 'pledges', lazy: async () => ({ Component: (await import('../pages/PledgeListPage')).default }) },
  { path: 'pledges/confirm', lazy: async () => ({ Component: (await import('../pages/PledgeConfirmPage')).default }) },
]
