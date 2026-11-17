import type { RouteObject } from 'react-router-dom'

/**
 * The giving screens of a Donor (inside the layout): Make Donation (`/donation`, not in the menu, as in the legacy; the event or organisation in
 * `location.state`). My Giving and Failed Donations follow in phase 3 slice B.
 */
export const givingRoutes: RouteObject[] = [
  { path: 'donation', lazy: async () => ({ Component: (await import('../pages/MakeDonationPage')).default }) },
]
