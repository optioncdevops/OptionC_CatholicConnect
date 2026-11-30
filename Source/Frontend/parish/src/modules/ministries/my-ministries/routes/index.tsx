import type { RouteObject } from 'react-router-dom'

/**
 * The Groups screens (menu feature 102): the cards of the signed-in user's ministries (`/ministry-groups`), the read-only detail of one (`/ministry-group`,
 * the ministry in `location.state`) and one of its meetings (`/ministry-group-meeting`).
 */
export const myMinistryRoutes: RouteObject[] = [
  { path: 'ministry-groups', lazy: async () => ({ Component: (await import('../pages/MyMinistriesPage')).default }) },
  { path: 'ministry-group', lazy: async () => ({ Component: (await import('../pages/MyMinistryPage')).default }) },
  { path: 'ministry-group-meeting', lazy: async () => ({ Component: (await import('../pages/MyMinistryMeetingPage')).default }) },
]