import type { RouteObject } from 'react-router-dom'

/** Family Formations (`/family-formations`, feature 308, phase 16 step F): the formation requests of the parish and the completed formations. */
export const familyFormationRoutes: RouteObject[] = [
  { path: 'family-formations', lazy: async () => ({ Component: (await import('../pages/FamilyFormationsPage')).default }) },
]
