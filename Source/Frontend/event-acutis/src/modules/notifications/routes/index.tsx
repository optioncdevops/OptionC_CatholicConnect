import type { RouteObject } from 'react-router-dom'

/** The notification screen of a signed-in participant (the router wraps it in the sign-in guard): `/notifications`. */
export const notificationRoutes: RouteObject[] = [
  { path: 'notifications', lazy: async () => ({ Component: (await import('../pages/NotificationListPage')).default }) },
]
