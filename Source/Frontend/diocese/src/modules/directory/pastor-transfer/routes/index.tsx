import type { RouteObject } from 'react-router-dom'

/** The Pastor Transfer screen (legacy `/pastor-transfer`; menu "Transfer" under "Members", feature 33): one page, no add or edit form. */
export const pastorTransferRoutes: RouteObject[] = [
  { path: 'pastor-transfer', lazy: async () => ({ Component: (await import('../pages/PastorTransferPage')).default }) },
]
