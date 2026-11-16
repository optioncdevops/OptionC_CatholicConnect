import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { InvitationInput, InvitationPage, InvitationQuery, InvitationSendResult, PromotionEventPick, PromotionEventPickQuery, ShareLinks } from '../types/Promotion.types'

const route = (action: string) => apiPath('event', 'Invitation', action)

/**
 * Promotions (Event API, `InvitationController`, the Events right): the share links and the invitations of one event of the signed-in user's
 * parish. The event id travels in the query string and a send is JSON; the parish and the user are never sent. The history is paged, sorted and
 * searched on the server (rule F-14). Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const promotionService = {
  shareLinks: async (eventId: number): Promise<ApiResult<ShareLinks>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ShareLinks>>(route('GetShareLinks'), { params: { eventId } })),

  invitations: async (query: InvitationQuery): Promise<ApiResult<InvitationPage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InvitationPage>>(route('GetInvitations'), { params: query })),

  /** Saves the invitation and sends its mails (201); the message says whether the mails went out (mail is off in every environment for now). */
  send: async (eventId: number, input: InvitationInput): Promise<ApiResult<InvitationSendResult>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<InvitationSendResult>>(route('SendInvitation'), input, { params: { eventId } })),

  /** One page of the events of the parish for the event picker (`Event/GetEvents`). */
  events: async (query: PromotionEventPickQuery): Promise<ApiResult<PagedResult<PromotionEventPick>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<PromotionEventPick>>>(apiPath('event', 'Event', 'GetEvents'), { params: query })),
}
