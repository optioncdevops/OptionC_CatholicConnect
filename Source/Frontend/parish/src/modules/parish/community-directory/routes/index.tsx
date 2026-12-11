import type { RouteObject } from 'react-router-dom'

/** The Community Directory page (`/community-directory`, feature 311): read only, one tab per list. */
export const communityDirectoryRoutes: RouteObject[] = [
  { path: 'community-directory', lazy: async () => ({ Component: (await import('../pages/CommunityDirectoryListPage')).default }) },
]
