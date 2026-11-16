import type { RouteObject } from 'react-router-dom'

/**
 * The pledge screens of a Donor (inside the layout): My Commitments (menu path `/my-commitments`) and the pledge page (`/my-commitments/pledge`,
 * not in the menu; the event id in `location.state` when opened from the Edit of an item pledge).
 */
export const commitmentRoutes: RouteObject[] = [
  { path: 'my-commitments', lazy: async () => ({ Component: (await import('../pages/CommitmentListPage')).default }) },
  { path: 'my-commitments/pledge', lazy: async () => ({ Component: (await import('../pages/PledgeFormPage')).default }) },
]
