import type { PageQuery } from '@app/api/unwrapEnvelope'

/** One notification of the signed-in user (`Notification/GetNotifications`, `Notification/GetNotificationSummary`). */
export interface NotificationRow {
  id: number
  title: string
  content: string | null
  /** The route of the app the notification points to, or null. */
  linkPath: string | null
  createdAt: string
  /** When it was read, or null while unread. */
  readAt: string | null
  fromName: string | null
}

/** The bell of the header: the unread count and the five newest unread notifications. */
export interface NotificationSummary {
  unreadCount: number
  latest: NotificationRow[]
}

/** The query of the list: the shared paging (newest first; no search, no sort) and whether only the unread ones are listed. */
export interface NotificationQuery extends Pick<PageQuery, 'pageNumber' | 'pageSize'> {
  unreadOnly: boolean
}
