import type { RouteObject } from 'react-router-dom'

/** The Archived Users screen (feature 86): the list (`/archived-members`) with the restore action. */
export const archivedMemberRoutes: RouteObject[] = [
  { path: 'archived-members', lazy: async () => ({ Component: (await import('../pages/ArchivedMemberListPage')).default }) },
]
