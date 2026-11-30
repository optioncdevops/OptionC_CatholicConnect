import type { RouteObject } from 'react-router-dom'

/** Parishes: the parish links of the congregation (read only) and Propose Parish (`/propose-parish`). */
export const parishRoutes: RouteObject[] = [
  { path: 'parishes', lazy: async () => ({ Component: (await import('../pages/ParishListPage')).default }) },
  { path: 'propose-parish', lazy: async () => ({ Component: (await import('../pages/ParishProposalFormPage')).default }) },
]
