import type { RouteObject } from 'react-router-dom'

/** The Family Profile of the Member Portal (`/family-profile`, menu "My Family", feature 301): the signed-in member's own family, read only. */
export const familyProfileRoutes: RouteObject[] = [
  { path: 'family-profile', lazy: async () => ({ Component: (await import('../pages/FamilyProfilePage')).default }) },
]
