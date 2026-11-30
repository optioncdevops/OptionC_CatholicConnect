import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient, type RequestConfig } from '@app/config/httpClient'
import type {
  LegacyNotificationForm,
  LegacyNotificationListPage,
  NotificationSaveInput,
  ParishNotification,
  ParishNotificationInput,
  ParishNotificationOptions,
  ParishNotificationQuery,
  ParishNotificationSummary,
} from '../types/Notification.types'

/** A route of the legacy `Notifications` controller through the Diocese API's guarded forwarder (`/diocese/api/v1/Legacy/Notifications/{Action}`). */
const legacy = (action: string) => apiPath('diocese', 'Legacy/Notifications', action)

/** A route of the Diocese API's `ParishNotification` controller. */
const parish = (action: string) => apiPath('diocese', 'ParishNotification', action)

/** The `notificationId` the legacy `GetForm` reads as "a new notification" (any value not above zero). */
const NEW_NOTIFICATION_ID = -1

/** A read of the legacy API: the answer as an `ApiResult`, or `null` data for a 204 with no body. */
const read = async <T>(url: string, config?: RequestConfig): Promise<ApiResult<T | null>> => {
  const body = await httpClient.get<ApiResponse<T | null> | undefined>(url, config)
  return body ? unwrapEnvelope(body) : { data: null, statusCode: 204, statusMessage: '' }
}

/**
 * The Notification pages' calls to the legacy school system. The Diocese API adds the diocese and the legacy user itself (`dioceseId`,
 * `siteLoginId`), so this service never sends them. Every method returns an `ApiResult` with the API's message (rule F-11); the legacy
 * answers are turned into the pages' types by `utils/notificationUtils.ts`.
 */
export const notificationService = {
  /** The notifications the signed-in legacy user entered that end within the last 7 days or later (legacy `Notifications/GetList`; `null` when none). Not paged by the legacy API. */
  list: async (): Promise<ApiResult<LegacyNotificationListPage | null>> => read<LegacyNotificationListPage>(legacy('GetList')),

  /**
   * The school options and user groups of the form and, with an id, the notification itself (legacy `Notifications/GetForm`). Always Catholic
   * schools only: the owner dropped Religious Ed, so `includeReligiousEdSchools` is false and the legacy list carries no Religious Ed option.
   */
  form: async (notificationId: number | undefined): Promise<ApiResult<LegacyNotificationForm | null>> =>
    read<LegacyNotificationForm>(legacy('GetForm'), { params: { includeCatholicSchools: true, includeReligiousEdSchools: false, notificationId: notificationId ?? NEW_NOTIFICATION_ID } }),

  /** Adds (`notificationId` 0) or updates a notification and its targets (legacy `Notifications/SaveNotification`; `resultData` is `null`). */
  save: async (input: NotificationSaveInput): Promise<ApiResult<unknown>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<unknown>>(legacy('SaveNotification'), input)),

  /** Cancels a notification (legacy `Notifications/CancelNotification`; one not started yet is removed instead). */
  cancel: async (notificationId: number): Promise<ApiResult<unknown>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<unknown>>(legacy('CancelNotification'), { notificationId })),
}

/**
 * The parish notifications of the signed-in user's diocese (Diocese API, `ParishNotificationController`): the list is paged, sorted and
 * searched on the server (rule F-14). The diocese and the sender are never sent: the API takes them from the token. Every method returns an
 * `ApiResult` with the API's message (rule F-11).
 */
export const parishNotificationService = {
  /** One page of the diocese's parish notifications, newest first unless sorted by title; `search` matches the title. */
  list: async (query: ParishNotificationQuery): Promise<ApiResult<PagedResult<ParishNotificationSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ParishNotificationSummary>>>(parish('GetParishNotifications'), { params: query })),

  /** One parish notification with its text and parishes (404 when it is not the diocese's). */
  get: async (id: number): Promise<ApiResult<ParishNotification>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ParishNotification>>(parish('GetParishNotification'), { params: { id } })),

  /** The vicariates and parishes of the diocese the form can choose. */
  options: async (): Promise<ApiResult<ParishNotificationOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ParishNotificationOptions>>(parish('GetParishNotificationOptions'))),

  /** Sends a parish notification at once (201; 422 when a vicariate or parish is not the diocese's or no parish user matches). */
  send: async (input: ParishNotificationInput): Promise<ApiResult<unknown>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<unknown>>(parish('SaveParishNotification'), input)),

  /** Cancels a parish notification (409 when it is already cancelled). */
  cancel: async (id: number): Promise<ApiResult<unknown>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<unknown>>(parish('CancelParishNotification'), { id })),
}
