import type { RouteObject } from 'react-router-dom'

/** Notifications (the bell's View All) and Notification Preferences; open to every signed-in person. */
export const notificationsRoutes: RouteObject[] = [
  { path: 'notifications', lazy: async () => ({ Component: (await import('../pages/NotificationsPage')).default }) },
  { path: 'notification-preferences', lazy: async () => ({ Component: (await import('../pages/NotificationPreferencesPage')).default }) },
]
