import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  InKindEventPick,
  InKindEventPickQuery,
  InKindGift,
  InKindGiftInput,
  InKindGiftPage,
  InKindGiftQuery,
  InKindHeader,
  InKindItem,
  InKindItemInput,
  InKindItemList,
} from '../types/InKindGift.types'

const route = (action: string) => apiPath('event', 'InKindItem', action)

/**
 * In-kind items and donor gifts (Event API, `InKindItemController`): the items of one event of the signed-in user's parish and the gifts recorded
 * against them. The event and the row ids travel in the query string, a save is JSON; the parish and the user are never sent. The item list is the
 * whole bounded list, the gift list is paged, sorted and searched on the server (rule F-14). Every method returns an `ApiResult` with the API's
 * message (rule F-11).
 */
export const inKindGiftService = {
  list: async (eventId: number): Promise<ApiResult<InKindItemList>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InKindItemList>>(route('GetInKindItems'), { params: { eventId } })),

  /** One item with the event header (404 for an item that is not of the event). */
  get: async (eventId: number, id: number): Promise<ApiResult<InKindHeader & { item: InKindItem }>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InKindHeader & { item: InKindItem }>>(route('GetInKindItemById'), { params: { eventId, id } })),

  /** Adds an item (201, active); the answer's data is the new item id. */
  create: async (eventId: number, input: InKindItemInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveInKindItem'), input, { params: { eventId } })),

  update: async (eventId: number, id: number, input: InKindItemInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateInKindItem'), input, { params: { eventId, id } })),

  /** Deletes an item that has no gifts (409 otherwise: deactivate it instead). */
  remove: async (eventId: number, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteInKindItem'), { params: { eventId, id } })),

  /** Activates or deactivates an item; an inactive item takes no new gifts. */
  setActive: async (eventId: number, id: number, isActive: boolean): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SetInKindItemActive'), null, { params: { eventId, id, isActive } })),

  gifts: async (query: InKindGiftQuery): Promise<ApiResult<InKindGiftPage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InKindGiftPage>>(route('GetInKindGifts'), { params: query })),

  gift: async (eventId: number, id: number): Promise<ApiResult<InKindGift>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InKindGift>>(route('GetInKindGiftById'), { params: { eventId, id } })),

  /** Adds a gift to an active item (201); the answer's data is the new gift id. */
  createGift: async (eventId: number, itemId: number, input: InKindGiftInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveInKindGift'), input, { params: { eventId, itemId } })),

  updateGift: async (eventId: number, id: number, input: InKindGiftInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateInKindGift'), input, { params: { eventId, id } })),

  removeGift: async (eventId: number, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteInKindGift'), { params: { eventId, id } })),

  /** One page of the events of the parish for the event picker (`Event/GetEvents`). */
  events: async (query: InKindEventPickQuery): Promise<ApiResult<PagedResult<InKindEventPick>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<InKindEventPick>>>(apiPath('event', 'Event', 'GetEvents'), { params: query })),
}
