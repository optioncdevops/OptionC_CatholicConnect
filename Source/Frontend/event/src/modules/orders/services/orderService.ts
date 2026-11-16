import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { OrderEventPick, OrderEventPickQuery, OrderPage, OrderQuery } from '../types/Order.types'

/**
 * Orders (Event API, `OrderController`): the bookings of one event of the signed-in user's parish, read only. The list is paged, sorted and
 * searched on the server (rule F-14); the parish is never sent. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const orderService = {
  list: async (query: OrderQuery): Promise<ApiResult<OrderPage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<OrderPage>>(apiPath('event', 'Order', 'GetOrders'), { params: query })),

  /** One page of the events of the parish for the event picker (`Event/GetEvents`). */
  events: async (query: OrderEventPickQuery): Promise<ApiResult<PagedResult<OrderEventPick>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<OrderEventPick>>>(apiPath('event', 'Event', 'GetEvents'), { params: query })),
}
