import type { PageQuery } from '@app/api/unwrapEnvelope'

/** One notification of the signed-in participant (`ParticipantNotification/GetNotifications`). */
export interface ParticipantNotification {
  id: number
  eventId: number | null
  eventName: string | null
  title: string
  message: string
  isRead: boolean
  createdAt: string
}

/** The unread count and the latest five notifications (`GetNotificationSummary`, the header bell). */
export interface NotificationSummary {
  unreadCount: number
  latest: ParticipantNotification[]
}

/** The query of the notification list: the page and the sort. */
export type NotificationQuery = PageQuery
