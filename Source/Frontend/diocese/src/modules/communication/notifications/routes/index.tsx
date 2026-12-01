import type { RouteObject } from 'react-router-dom'
import { NOTIFICATION_PATHS } from '../utils/notificationUtils'

const list = async () => ({ Component: (await import('../pages/NotificationListPage')).default })
const form = async () => ({ Component: (await import('../pages/NotificationFormPage')).default })

/**
 * The Notification pages (menu "Notification", feature 51), served by the legacy school system through the Diocese API's forwarder: the list,
 * and the add and edit form (the id in `location.state`). The paths come from `NOTIFICATION_PATHS`, so the menu route and the screens use the same text.
 */
export const notificationRoutes: RouteObject[] = [
  { path: NOTIFICATION_PATHS.list.slice(1), lazy: list },
  { path: NOTIFICATION_PATHS.add.slice(1), lazy: form },
  { path: NOTIFICATION_PATHS.edit.slice(1), lazy: form },
]
