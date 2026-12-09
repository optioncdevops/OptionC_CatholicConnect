import type { RouteObject } from 'react-router-dom'

/** The Family Transfer of the Member Portal (`/family-transfer`, menu "My Family", feature 306, phase 16 step E). */
export const myFamilyTransferRoutes: RouteObject[] = [
  { path: 'family-transfer', lazy: async () => ({ Component: (await import('../pages/MyFamilyTransferPage')).default }) },
]
