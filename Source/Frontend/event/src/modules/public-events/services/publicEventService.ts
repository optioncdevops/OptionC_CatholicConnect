import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult, type PageQuery } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { PledgeInput, PricePreview, PricePreviewQuery, PublicEventCard, PublicEventDetail, PublicFileKind, PublicRegistrationForm, PublicTicketPage } from '../types/PublicEvent.types'

const route = (action: string) => apiPath('event', 'PublicEvent', action)

/**
 * The public event page (Event API, `PublicEventController`, anonymous): the landing page, the ticket picker, the price of a line and the public
 * images. Every method returns an `ApiResult` with the API's message (rule F-11); the image is the one exception and returns the file.
 */
export const publicEventService = {
  /** One page of the public events that have not ended, searched on the server (the find-events list). */
  list: async (query: PageQuery): Promise<ApiResult<PagedResult<PublicEventCard>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<PublicEventCard>>>(route('GetEvents'), { params: query, skipAuthRedirect: true })),

  /** The public page of an event; an event that is not public is a 404. */
  get: async (eventId: number): Promise<ApiResult<PublicEventDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PublicEventDetail>>(route('GetEvent'), { params: { eventId }, skipAuthRedirect: true })),

  /** The event an encrypted public link (the e value of the address) stands for; a token that is not valid is a 404. */
  resolveLink: async (token: string): Promise<ApiResult<{ eventId: number }>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<{ eventId: number }>>(route('ResolveLink'), { params: { token }, skipAuthRedirect: true })),

  /** The registration form of an event: its title, description and extra questions. */
  registrationForm: async (eventId: number): Promise<ApiResult<PublicRegistrationForm>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PublicRegistrationForm>>(route('GetRegistrationForm'), { params: { eventId }, skipAuthRedirect: true })),

  /** The live tickets with what is left and their offers of today. */
  tickets: async (eventId: number): Promise<ApiResult<PublicTicketPage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PublicTicketPage>>(route('GetTickets'), { params: { eventId }, skipAuthRedirect: true })),

  /** The server price of one line (the quantity must be within the tickets per order, else a 422). */
  pricePreview: async (query: PricePreviewQuery): Promise<ApiResult<PricePreview>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PricePreview>>(route('GetPricePreview'), { params: query, skipAuthRedirect: true })),

  /** Records a pledge a visitor made on the public page (`PublicEvent/Donate`); nothing is charged and the organiser sees it under Money > Pledges. */
  donate: async (input: PledgeInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('Donate'), input, { skipAuthRedirect: true })),

  /** A public image as an image file (anonymous, but fetched as a blob like every file of the apps). */
  file: async (eventId: number, kind: PublicFileKind, id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetEventFile'), { params: { eventId, kind, id }, responseType: 'blob', skipRetry: true, skipAuthRedirect: true }),
}
