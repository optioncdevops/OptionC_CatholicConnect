import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { PledgeInput, PricePreview, PricePreviewQuery, PublicEventCard, PublicEventDetail, PublicEventQuery, PublicFileKind, PublicTicketPage } from '../types/PublicEvent.types'

const route = (action: string) => apiPath('event', 'PublicEvent', action)

/**
 * The public events (Event API, `PublicEventController`, anonymous): the find-events list, the landing page, the ticket picker, the price of
 * a line and the public images. The list is paged and searched on the server (rule F-14). Every method returns an `ApiResult` with the API's
 * message (rule F-11); the image is the one exception and returns the file.
 */
export const publicEventService = {
  list: async (query: PublicEventQuery): Promise<ApiResult<PagedResult<PublicEventCard>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<PublicEventCard>>>(route('GetEvents'), { params: query })),

  /** The public page of an event; an event that is not public is a 404. */
  get: async (eventId: number): Promise<ApiResult<PublicEventDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PublicEventDetail>>(route('GetEvent'), { params: { eventId } })),

  /** The live tickets with what is left and their offers of today. */
  tickets: async (eventId: number): Promise<ApiResult<PublicTicketPage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PublicTicketPage>>(route('GetTickets'), { params: { eventId } })),

  /** The server price of one line (the quantity must be within the tickets per order, else a 422). */
  pricePreview: async (query: PricePreviewQuery): Promise<ApiResult<PricePreview>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PricePreview>>(route('GetPricePreview'), { params: query })),

  /** Records a pledge (Donate Now); nothing is charged. A 201 answers the new pledge id; a 409 says why the event takes no pledge now. */
  donate: async (input: PledgeInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('Donate'), input)),

  /** A public image as an image file (anonymous, but fetched as a blob like every file of the apps). */
  file: async (eventId: number, kind: PublicFileKind, id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetEventFile'), { params: { eventId, kind, id }, responseType: 'blob', skipRetry: true }),
}
