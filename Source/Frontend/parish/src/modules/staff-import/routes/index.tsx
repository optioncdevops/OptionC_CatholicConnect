import type { RouteObject } from 'react-router-dom'

/** The staff import (feature 7, reached from the Staff screen): `/import-staff`. */
export const staffImportRoutes: RouteObject[] = [
  { path: 'import-staff', lazy: async () => ({ Component: (await import('../pages/StaffImportPage')).default }) },
]
