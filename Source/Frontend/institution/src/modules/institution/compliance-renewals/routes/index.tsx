import type { RouteObject } from 'react-router-dom'

/** Compliance Renewals (menu group Institution, feature 6, IN5-8): the list of the renewal and expiry dates of the current staff. */
export const complianceRenewalRoutes: RouteObject[] = [
  { path: 'compliance-renewals', lazy: async () => ({ Component: (await import('../pages/ComplianceRenewalListPage')).default }) },
]
