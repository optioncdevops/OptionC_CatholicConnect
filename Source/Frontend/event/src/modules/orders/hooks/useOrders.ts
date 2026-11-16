import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { orderService } from '../services/orderService'
import type { OrderEventPickQuery, OrderQuery } from '../types/Order.types'

/** Query keys of the orders module; the list key holds the whole query. */
export const orderKeys = {
  list: (query: OrderQuery) => ['orders', 'list', query] as const,
  events: (query: OrderEventPickQuery) => ['orders', 'events', query] as const,
}

/** One page of the orders of the event; the previous rows stay on screen while the next page loads. No event (id 0), no call. */
export const useOrderList = (query: OrderQuery) =>
  useQuery({ queryKey: orderKeys.list(query), queryFn: () => orderService.list(query), select: (result) => result.data, enabled: query.eventId > 0, placeholderData: keepPreviousData })

/** The first page of the events that match the typed text, for the event picker; the previous page stays while the next one loads. */
export const useOrderEventPicks = (query: OrderEventPickQuery) =>
  useQuery({ queryKey: orderKeys.events(query), queryFn: () => orderService.events(query), select: (result) => result.data.items, placeholderData: keepPreviousData })
