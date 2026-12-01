export type { NotificationEntry, NotificationPreferences, NotificationType } from '@prototype'

/** The filters of the Notifications page. */
export interface NotificationFilters {
  type: string | null
  status: string | null
}
