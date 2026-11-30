import type { RouteObject } from 'react-router-dom'

/** The Data Acquisition screen (legacy `/data-acquisition`; menu "Data Acquisition", feature 66): one page, a tab per support list. */
export const dataAcquisitionRoutes: RouteObject[] = [
  { path: 'data-acquisition', lazy: async () => ({ Component: (await import('../pages/DataAcquisitionListPage')).default }) },
]
