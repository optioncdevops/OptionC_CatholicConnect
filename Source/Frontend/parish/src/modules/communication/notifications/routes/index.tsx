import type { RouteObject } from 'react-router-dom'

/** The Notifications screen (every signed-in user): the list (`/notifications`) of the user's own notifications. */
export const notificationRoutes: RouteObject[] = [
  { path: 'notifications', lazy: async () => ({ Component: (await import('../pages/NotificationListPage')).default }) },
]
