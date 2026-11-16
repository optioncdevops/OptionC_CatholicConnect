import type { RouteObject } from 'react-router-dom'

/**
 * The donation screens of an Admin (inside the layout): Donation Details (menu path `/donations`), In Hand Cash/Gift/Check (menu path
 * `/in-hand`) and the single donor view (`/donations/donor`, not in the menu; the donor id in `location.state`).
 */
export const donationRoutes: RouteObject[] = [
  { path: 'donations', lazy: async () => ({ Component: (await import('../pages/DonationListPage')).default }) },
  { path: 'donations/donor', lazy: async () => ({ Component: (await import('../pages/DonorDonationsPage')).default }) },
  { path: 'in-hand', lazy: async () => ({ Component: (await import('../pages/InHandFormPage')).default }) },
]
