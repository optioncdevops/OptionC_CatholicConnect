import type { RouteObject } from 'react-router-dom'

/**
 * The giving screens of a Donor (inside the layout): Make Donation (`/donation`, not in the menu, as in the legacy; the event or organisation,
 * or the schedule or money pledge it edits, in `location.state`), My Giving (`/my-giving`, menu 313) and Failed Donations (`/failed-donation`,
 * menu 315).
 */
export const givingRoutes: RouteObject[] = [
  { path: 'donation', lazy: async () => ({ Component: (await import('../pages/MakeDonationPage')).default }) },
  { path: 'my-giving', lazy: async () => ({ Component: (await import('../pages/MyGivingPage')).default }) },
  { path: 'failed-donation', lazy: async () => ({ Component: (await import('../pages/FailedDonationPage')).default }) },
]
