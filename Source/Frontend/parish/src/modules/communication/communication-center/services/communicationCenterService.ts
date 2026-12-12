import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type {
  CenterNotificationQuery, CenterNotificationRow, CenterNotificationSummary, CommunicationPreferences, CommunicationQuery, ConversationMessageRow, ConversationReplyInput,
  ConversationRow, ConversationStartInput, MessageRecipientRow, NewsletterSubscriptionInput, NewsletterSubscriptionRow, PastorPostInput, PastorPostQuery, PastorPostRow,
  PastorPostSummary, PrayerRequestInput, PrayerRequestRow,
} from '../types/CommunicationCenter.types'

const route = (action: string) => apiPath('parish', 'CommunicationCenter', action)
const notificationRoute = (action: string) => apiPath('parish', 'Notification', action)

/** The prayer lists of `CommunicationCenterController`. */
export type PrayerList = 'GetPrayerWall' | 'GetMyPrayerRequests' | 'GetClergyPrayerRequests'

/**
 * Communication Center (Parish API, `CommunicationCenterController` and `NotificationController`, any signed-in user): the user and the parish are never sent,
 * the API takes them from the token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const communicationCenterService = {
  preferences: async (): Promise<ApiResult<CommunicationPreferences>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CommunicationPreferences>>(route('GetCommunicationPreferences'))),

  savePreferences: async (input: CommunicationPreferences): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveCommunicationPreferences'), input)),

  prayers: async (list: PrayerList, query: CommunicationQuery): Promise<ApiResult<PagedResult<PrayerRequestRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<PrayerRequestRow>>>(route(list), { params: query })),

  /** Answers the new identifier. */
  savePrayer: async (input: PrayerRequestInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SavePrayerRequest'), input)),

  /** Answers 1 when "I prayed" was added and 2 when it was removed. */
  togglePrayed: async (id: number): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number>>(route('TogglePrayerRequestPrayed'), { id })),

  conversations: async (query: CommunicationQuery): Promise<ApiResult<PagedResult<ConversationRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ConversationRow>>>(route('GetConversations'), { params: query })),

  messages: async (query: CommunicationQuery & { id: number }): Promise<ApiResult<PagedResult<ConversationMessageRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ConversationMessageRow>>>(route('GetConversationMessages'), { params: query })),

  /** The pastor and associate pastors of the parish a new message can go to. */
  recipients: async (): Promise<ApiResult<MessageRecipientRow[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MessageRecipientRow[]>>(route('GetMessageRecipients'))),

  /** Answers the new conversation identifier. */
  startConversation: async (input: ConversationStartInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('StartConversation'), input)),

  /** Answers the new message identifier (the attachments are sent to it next). */
  reply: async (input: ConversationReplyInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('ReplyConversation'), input)),

  /** Stores one file on the user's own message (multipart); answers the new attachment identifier. */
  attach: async (messageId: number, file: File): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveConversationAttachment'), toFormData({ messageId, file }))),

  /** One attached file, read back as a file (never a path). */
  attachment: async (id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetConversationAttachment'), { params: { id }, responseType: 'blob' }),

  markConversationRead: async (id: number): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number>>(route('MarkConversationRead'), { id })),

  pastorPosts: async (query: PastorPostQuery): Promise<ApiResult<PagedResult<PastorPostRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<PastorPostRow>>>(route('GetPastorPosts'), { params: query })),

  pastorPostSummary: async (): Promise<ApiResult<PastorPostSummary>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PastorPostSummary>>(route('GetPastorPostSummary'))),

  /** Parish office only; answers the new identifier. */
  savePastorPost: async (input: PastorPostInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SavePastorPost'), input)),

  /** Parish office only. */
  deletePastorPost: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('DeletePastorPost'), { id })),

  newsletters: async (): Promise<ApiResult<NewsletterSubscriptionRow[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<NewsletterSubscriptionRow[]>>(route('GetNewsletterSubscriptions'))),

  saveNewsletter: async (input: NewsletterSubscriptionInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveNewsletterSubscription'), input)),

  unsubscribeAll: async (): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number>>(route('UnsubscribeAllNewsletters'), null)),

  notifications: async (query: CenterNotificationQuery): Promise<ApiResult<PagedResult<CenterNotificationRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CenterNotificationRow>>>(notificationRoute('GetNotifications'), { params: query })),

  notificationSummary: async (): Promise<ApiResult<CenterNotificationSummary>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CenterNotificationSummary>>(notificationRoute('GetNotificationSummary'))),

  markNotificationRead: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(notificationRoute('MarkNotificationRead'), { id })),

  markAllNotificationsRead: async (): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number>>(notificationRoute('MarkAllNotificationsRead'), null)),
}
