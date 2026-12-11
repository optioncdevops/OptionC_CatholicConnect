import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { OrderEventPick, OrderEventPickQuery, OrderPage, OrderQuery } from '../types/Order.types'

/**
 * Orders (Event API, `OrderController`): the bookings of one event of the signed-in user's parish, read and cancelled. The list is paged, sorted and
 * searched on the server (rule F-14); the parish is never sent. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const orderService = {
  list: async (query: OrderQuery): Promise<ApiResult<OrderPage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<OrderPage>>(apiPath('event', 'Order', 'GetOrders'), { params: query })),

  /** Cancels a Pending Payment or Confirmed booking (`PUT Order/CancelOrder?id`); the API answers the message the page shows. */
  cancel: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(apiPath('event', 'Order', 'CancelOrder'), null, { params: { id } })),

  /** One page of the events of the parish for the event picker (`Event/GetEvents`). */
  events: async (query: OrderEventPickQuery): Promise<ApiResult<PagedResult<OrderEventPick>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<OrderEventPick>>>(apiPath('event', 'Event', 'GetEvents'), { params: query })),
}
