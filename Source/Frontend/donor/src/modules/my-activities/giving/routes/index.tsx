import type { RouteObject } from 'react-router-dom'

/**
 * The giving screens of a Donor (inside the layout): Make Donation (`/donation`, not in the menu, as in the legacy; the event or organisation,
 * or the schedule or money pledge it edits, in `location.state`), My Giving (`/my-giving`, menu 313) and My Payment Methods (`/payment-methods`,
 * menu 316: the saved cards and checking accounts Make Donation, the schedules and the wishlist are paid with).
 */
export const givingRoutes: RouteObject[] = [
  { path: 'donation', lazy: async () => ({ Component: (await import('../pages/MakeDonationPage')).default }) },
  { path: 'my-giving', lazy: async () => ({ Component: (await import('../pages/MyGivingPage')).default }) },
  { path: 'payment-methods', lazy: async () => ({ Component: (await import('../pages/PaymentMethodsPage')).default }) },
]

/**
 * Failed Donations of a Donor (`/failed-donation`, menu 315): the index child of the `reports` module's by-role route (the path is also the
 * Admin report, menu 219), nested by the router.
 */
export const failedDonationRoutes: RouteObject[] = [
  { index: true, lazy: async () => ({ Component: (await import('../pages/FailedDonationPage')).default }) },
]
