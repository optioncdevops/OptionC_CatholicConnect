import type { TableState } from '@app/components/dataTable'
import type { NotificationQuery, NotificationRow } from '../types/Notification.types'

/** The list page of the module, where a notification without a link opens. */
export const NOTIFICATIONS_PATH = '/notifications'

/** The Communication Center the bell opens (2026-12-09, owner request). */
export const COMMUNICATION_CENTER_PATH = '/communication-center'

/** The query of the list from the table state and the Unread Only switch. */
export const toNotificationQuery = (state: TableState, unreadOnly: boolean): NotificationQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  unreadOnly,
})

/** Where a notification opens: its route inside the app, else the list (a link that is not an app route is never followed). */
export const notificationTarget = (row: NotificationRow): string =>
  row.linkPath?.startsWith('/') && !row.linkPath.startsWith('//') ? row.linkPath : NOTIFICATIONS_PATH
