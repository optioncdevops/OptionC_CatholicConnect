import type { RouteObject } from 'react-router-dom'

/**
 * The Donations screen (feature 13, menu path `/donations`): the list of one event with the total (`/donations?eventId=12`, or the event picker);
 * the add and edit dialogs open on the list, so there is no separate form route.
 */
export const donationRoutes: RouteObject[] = [
  { path: 'donations', lazy: async () => ({ Component: (await import('../pages/DonationListPage')).default }) },
]
