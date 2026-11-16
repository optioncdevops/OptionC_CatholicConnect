import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { Discount, DiscountEventPick, DiscountEventPickQuery, DiscountInput, DiscountPage, DiscountQuery, DiscountTicket, PricePreview, PricePreviewQuery } from '../types/Discount.types'

const route = (action: string) => apiPath('event', 'Discount', action)

/**
 * Discounts (Event API, `DiscountController`): the discounts of one event of the signed-in user's parish. The event and the discount ids travel
 * in the query string and a save is JSON; the parish and the user are never sent. The list is paged, sorted and searched on the server (rule
 * F-14). Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const discountService = {
  list: async (query: DiscountQuery): Promise<ApiResult<DiscountPage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DiscountPage>>(route('GetDiscounts'), { params: query })),

  get: async (eventId: number, id: number): Promise<ApiResult<Discount>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Discount>>(route('GetDiscountById'), { params: { eventId, id } })),

  /** The tickets of the event for the Ticket select of the form and of the price preview. */
  tickets: async (eventId: number): Promise<ApiResult<DiscountTicket[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DiscountTicket[]>>(route('GetDiscountTickets'), { params: { eventId } })),

  /** The staff preview of an order: the amount, the discount and the total of `quantity` tickets of one ticket, computed by the API. */
  preview: async (query: PricePreviewQuery): Promise<ApiResult<PricePreview>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PricePreview>>(route('GetPricePreview'), { params: query })),

  /** Adds a discount (201); the answer's data is the new discount id. */
  create: async (eventId: number, input: DiscountInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveDiscount'), input, { params: { eventId } })),

  update: async (eventId: number, id: number, input: DiscountInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateDiscount'), input, { params: { eventId, id } })),

  remove: async (eventId: number, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteDiscount'), { params: { eventId, id } })),

  /** One page of the events of the parish for the event picker (`Event/GetEvents`). */
  events: async (query: DiscountEventPickQuery): Promise<ApiResult<PagedResult<DiscountEventPick>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<DiscountEventPick>>>(apiPath('event', 'Event', 'GetEvents'), { params: query })),
}
