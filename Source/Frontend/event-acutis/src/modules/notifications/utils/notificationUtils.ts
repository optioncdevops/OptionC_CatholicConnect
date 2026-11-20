import type { TableState } from '@app/components/dataTable'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import type { NotificationQuery, ParticipantNotification } from '../types/Notification.types'
import { NOTIFICATION_PAGE_LIMITS } from '../validators/Notification.validator'

/** The query of the notification list from the table state: the page (1 based), the size within the API maximum and the sort key. */
export const toNotificationQuery = (state: TableState): NotificationQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: Math.min(state.pageSize, NOTIFICATION_PAGE_LIMITS.pageSizeMax),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The date of a notification as shown in the list. */
export const notificationDateText = (row: ParticipantNotification): string => formatUtcDateTime(row.createdAt)
