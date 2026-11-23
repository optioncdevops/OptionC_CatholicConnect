import type { NonIndexRouteObject, RouteObject } from 'react-router-dom'

/**
 * The Admin reports of phase 6 (inside the layout), on the paths of the legacy Reports menu rows of `003`: Donor List (`/donor-report`, 214),
 * Donation By Individuals (`/individual-donation-report`, 215), Donation By Family (`/family-donation-report`, 216), Donor Groups
 * (`/group-details-report`, 217), Event Based Donation (`/event-donation-summary`, 218), Organization Based Donation
 * (`/organization-donation-summary`, 220) and Top Donor Details (`/top-donor-list`, no menu row, as the legacy).
 */
export const reportRoutes: RouteObject[] = [
  { path: 'donor-report', lazy: async () => ({ Component: (await import('../pages/DonorListReportPage')).default }) },
  { path: 'top-donor-list', lazy: async () => ({ Component: (await import('../pages/TopDonorListPage')).default }) },
  { path: 'individual-donation-report', lazy: async () => ({ Component: (await import('../pages/IndividualDonationReportPage')).default }) },
  { path: 'family-donation-report', lazy: async () => ({ Component: (await import('../pages/FamilyDonationReportPage')).default }) },
  { path: 'group-details-report', lazy: async () => ({ Component: (await import('../pages/DonorGroupReportPage')).default }) },
  { path: 'event-donation-summary', lazy: async () => ({ Component: (await import('../pages/EventDonationReportPage')).default }) },
  { path: 'organization-donation-summary', lazy: async () => ({ Component: (await import('../pages/OrganizationDonationReportPage')).default }) },
]

/**
 * `/failed-donation` by role (menu 219 Admin, 315 Donor): the Admin gets the Failed Donations report, any other role the route's children
 * (the router nests the `giving` module's `failedDonationRoutes` here, so neither module imports the other).
 */
export const failedDonationByRoleRoute: NonIndexRouteObject = {
  path: 'failed-donation',
  lazy: async () => ({ Component: (await import('../pages/FailedDonationByRolePage')).default }),
}
