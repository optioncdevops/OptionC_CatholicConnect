import type { RouteObject } from 'react-router-dom'

/** The families and members import (feature 5, reached from the Families screen): `/import-families`. */
export const familyImportRoutes: RouteObject[] = [
  { path: 'import-families', lazy: async () => ({ Component: (await import('../pages/FamilyImportPage')).default }) },
]
