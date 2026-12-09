import type { RouteObject } from 'react-router-dom'

/** Family Transfers (`/family-transfers`, feature 307, phase 16 step E): the transfer requests the parish sends and receives. */
export const familyTransferRoutes: RouteObject[] = [
  { path: 'family-transfers', lazy: async () => ({ Component: (await import('../pages/FamilyTransfersPage')).default }) },
]
