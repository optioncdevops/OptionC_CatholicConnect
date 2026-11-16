import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { NotificationQuery, NotificationSummary, ParticipantNotification } from '../types/Notification.types'

const route = (action: string) => apiPath('event', 'ParticipantNotification', action)

/** Notifications of the signed-in participant (Event API, `ParticipantNotificationController`, the Participant token). Every method returns an `ApiResult` (rule F-11). */
export const notificationService = {
  list: async (query: NotificationQuery): Promise<ApiResult<PagedResult<ParticipantNotification>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ParticipantNotification>>>(route('GetNotifications'), { params: query })),

  summary: async (): Promise<ApiResult<NotificationSummary>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<NotificationSummary>>(route('GetNotificationSummary'))),

  markRead: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('MarkNotificationRead'), undefined, { params: { id } })),
}
