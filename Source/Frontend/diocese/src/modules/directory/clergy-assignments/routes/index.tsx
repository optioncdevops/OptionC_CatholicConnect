import type { RouteObject } from 'react-router-dom'

/** Clergy Assignments And Records (menu "Clergy Assignments", Directory): one page with seven tabs, no add or edit form. */
export const clergyAssignmentRoutes: RouteObject[] = [
  { path: 'clergy-assignments', lazy: async () => ({ Component: (await import('../pages/ClergyAssignmentsPage')).default }) },
]
