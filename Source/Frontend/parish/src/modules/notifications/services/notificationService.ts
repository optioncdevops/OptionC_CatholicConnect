import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { NotificationQuery, NotificationRow, NotificationSummary } from '../types/Notification.types'

const route = (action: string) => apiPath('parish', 'Notification', action)

/**
 * Notifications (Parish API, `NotificationController`, any signed-in user): the signed-in user's own notifications. The user and the parish are never
 * sent: the API takes them from the token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const notificationService = {
  list: async (query: NotificationQuery): Promise<ApiResult<PagedResult<NotificationRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<NotificationRow>>>(route('GetNotifications'), { params: query })),

  summary: async (): Promise<ApiResult<NotificationSummary>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<NotificationSummary>>(route('GetNotificationSummary'))),

  markRead: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('MarkNotificationRead'), { id })),

  /** Answers the number of notifications marked. */
  markAllRead: async (): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number>>(route('MarkAllNotificationsRead'), null)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteNotification'), { params: { id } })),
}
