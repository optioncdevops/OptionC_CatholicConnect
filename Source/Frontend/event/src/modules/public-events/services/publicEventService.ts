import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { PricePreview, PricePreviewQuery, PublicEventContact, PublicEventDetail, PublicFileKind, PublicTicketPage } from '../types/PublicEvent.types'

const route = (action: string) => apiPath('event', 'PublicEvent', action)

/**
 * The public event page (Event API, `PublicEventController`, anonymous): the landing page, the ticket picker, the price of a line and the public
 * images. Every method returns an `ApiResult` with the API's message (rule F-11); the image is the one exception and returns the file.
 */
export const publicEventService = {
  /** The public page of an event; an event that is not public is a 404. */
  get: async (eventId: number): Promise<ApiResult<PublicEventDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PublicEventDetail>>(route('GetEvent'), { params: { eventId }, skipAuthRedirect: true })),

  /** The people in charge of a public event (name, job title, company, phone, e-mail); an event that is not public is a 404. */
  contacts: async (eventId: number): Promise<ApiResult<PublicEventContact[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PublicEventContact[]>>(route('GetEventContacts'), { params: { eventId }, skipAuthRedirect: true })),

  /** The live tickets with what is left and their offers of today. */
  tickets: async (eventId: number): Promise<ApiResult<PublicTicketPage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PublicTicketPage>>(route('GetTickets'), { params: { eventId }, skipAuthRedirect: true })),

  /** The server price of one line (the quantity must be within the tickets per order, else a 422). */
  pricePreview: async (query: PricePreviewQuery): Promise<ApiResult<PricePreview>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PricePreview>>(route('GetPricePreview'), { params: query, skipAuthRedirect: true })),

  /** A public image as an image file (anonymous, but fetched as a blob like every file of the apps). */
  file: async (eventId: number, kind: PublicFileKind, id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetEventFile'), { params: { eventId, kind, id }, responseType: 'blob', skipRetry: true, skipAuthRedirect: true }),
}
