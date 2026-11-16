import { keepPreviousData, useMutation, useQuery, useQueryClient, type QueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { discountService } from '../services/discountService'
import type { DiscountEventPickQuery, DiscountInput, DiscountQuery, PricePreview, PricePreviewQuery } from '../types/Discount.types'

/** Query keys of the discounts module: one place, so a mutation invalidates exactly what it changed. The list keys hold the whole query. */
export const discountKeys = {
  lists: ['discounts', 'list'] as const,
  list: (query: DiscountQuery) => ['discounts', 'list', query] as const,
  details: ['discounts', 'detail'] as const,
  detail: (eventId: number, id: number) => ['discounts', 'detail', eventId, id] as const,
  tickets: (eventId: number) => ['discounts', 'tickets', eventId] as const,
  events: (query: DiscountEventPickQuery) => ['discounts', 'events', query] as const,
}

/** Refetches the lists and the open discount after a change. */
const invalidateDiscounts = async (client: QueryClient): Promise<void> => {
  await Promise.all([client.invalidateQueries({ queryKey: discountKeys.lists }), client.invalidateQueries({ queryKey: discountKeys.details })])
}

/** One page of the discounts of the event; the previous rows stay on screen while the next page loads. No event (id 0), no call. */
export const useDiscountList = (query: DiscountQuery) =>
  useQuery({ queryKey: discountKeys.list(query), queryFn: () => discountService.list(query), select: (result) => result.data, enabled: query.eventId > 0, placeholderData: keepPreviousData })

/** The discount of the edit form, read from the API every time the page opens (never from a cache). No id, no call. */
export const useDiscount = (eventId: number, id: number | undefined) =>
  useQuery({
    queryKey: discountKeys.detail(eventId, id ?? 0),
    queryFn: () => discountService.get(eventId, id ?? 0),
    select: (result) => result.data,
    enabled: id !== undefined,
    gcTime: 0,
    refetchOnWindowFocus: false,
  })

/** The tickets of the event for the Ticket select; no event (id 0), no call. */
export const useDiscountTickets = (eventId: number) =>
  useQuery({ queryKey: discountKeys.tickets(eventId), queryFn: () => discountService.tickets(eventId), select: (result) => result.data, enabled: eventId > 0 })

/** The first page of the events that match the typed text, for the event picker; the previous page stays while the next one loads. */
export const useDiscountEventPicks = (query: DiscountEventPickQuery) =>
  useQuery({ queryKey: discountKeys.events(query), queryFn: () => discountService.events(query), select: (result) => result.data.items, placeholderData: keepPreviousData })

/** The price preview of an order, asked on demand (the button), never cached: it answers with the `ApiResult` for the card. */
export function usePricePreview() {
  return useMutation({ mutationFn: (query: PricePreviewQuery): Promise<ApiResult<PricePreview>> => discountService.preview(query) })
}

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists refetch. */
export function useCreateDiscount() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, input }: { eventId: number; input: DiscountInput }): Promise<ApiResult<number>> => discountService.create(eventId, input),
    onSuccess: () => invalidateDiscounts(client),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the discounts refetch. */
export function useUpdateDiscount() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id, input }: { eventId: number; id: number; input: DiscountInput }): Promise<ApiResult<null>> => discountService.update(eventId, id, input),
    onSuccess: () => invalidateDiscounts(client),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the discounts refetch. */
export function useDeleteDiscount() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id }: { eventId: number; id: number }): Promise<ApiResult<null>> => discountService.remove(eventId, id),
    onSuccess: () => invalidateDiscounts(client),
  })
}
