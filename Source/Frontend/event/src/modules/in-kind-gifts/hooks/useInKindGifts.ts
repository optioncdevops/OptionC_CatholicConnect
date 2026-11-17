import { keepPreviousData, useMutation, useQuery, useQueryClient, type QueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { inKindGiftService } from '../services/inKindGiftService'
import type { InKindEventPickQuery, InKindGiftInput, InKindGiftQuery, InKindItemInput } from '../types/InKindGift.types'

/** Query keys of the in-kind gifts module: one place, so a mutation invalidates exactly what it changed. */
export const inKindKeys = {
  all: ['in-kind-gifts'] as const,
  items: (eventId: number) => ['in-kind-gifts', 'items', eventId] as const,
  gifts: (query: InKindGiftQuery) => ['in-kind-gifts', 'gifts', query] as const,
  events: (query: InKindEventPickQuery) => ['in-kind-gifts', 'events', query] as const,
}

/** Refetches the items and the open gift page after a change (the received quantities change with every gift). */
const invalidateInKind = (client: QueryClient): Promise<void> => client.invalidateQueries({ queryKey: inKindKeys.all })

/** The whole item list of the event with the header (at most 200 items). No event (id 0), no call. */
export const useInKindItemList = (eventId: number) =>
  useQuery({ queryKey: inKindKeys.items(eventId), queryFn: () => inKindGiftService.list(eventId), select: (result) => result.data, enabled: eventId > 0 })

/** One page of the gifts of an item; the previous rows stay on screen while the next page loads. */
export const useInKindGiftList = (query: InKindGiftQuery) =>
  useQuery({ queryKey: inKindKeys.gifts(query), queryFn: () => inKindGiftService.gifts(query), select: (result) => result.data, enabled: query.eventId > 0 && query.itemId > 0, placeholderData: keepPreviousData })

/** The first page of the events that match the typed text, for the event picker; the previous page stays while the next one loads. */
export const useInKindEventPicks = (query: InKindEventPickQuery) =>
  useQuery({ queryKey: inKindKeys.events(query), queryFn: () => inKindGiftService.events(query), select: (result) => result.data.items, placeholderData: keepPreviousData })

/** An item add answers with the `ApiResult` (and the new id) for the page's toast; the items refetch. */
export function useCreateInKindItem() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, input }: { eventId: number; input: InKindItemInput }): Promise<ApiResult<number>> => inKindGiftService.create(eventId, input),
    onSuccess: () => invalidateInKind(client),
  })
}

/** An item update answers with the `ApiResult` for the page's toast; the items refetch. */
export function useUpdateInKindItem() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id, input }: { eventId: number; id: number; input: InKindItemInput }): Promise<ApiResult<null>> => inKindGiftService.update(eventId, id, input),
    onSuccess: () => invalidateInKind(client),
  })
}

/** An item delete answers with the `ApiResult` for the page's toast; the items refetch. */
export function useDeleteInKindItem() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id }: { eventId: number; id: number }): Promise<ApiResult<null>> => inKindGiftService.remove(eventId, id),
    onSuccess: () => invalidateInKind(client),
  })
}

/** Activating or deactivating an item answers with the `ApiResult` for the page's toast; the items refetch. */
export function useSetInKindItemActive() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id, isActive }: { eventId: number; id: number; isActive: boolean }): Promise<ApiResult<null>> => inKindGiftService.setActive(eventId, id, isActive),
    onSuccess: () => invalidateInKind(client),
  })
}

/** A gift add answers with the `ApiResult` (and the new id); the items and the gifts refetch. */
export function useCreateInKindGift() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, itemId, input }: { eventId: number; itemId: number; input: InKindGiftInput }): Promise<ApiResult<number>> => inKindGiftService.createGift(eventId, itemId, input),
    onSuccess: () => invalidateInKind(client),
  })
}

/** A gift update answers with the `ApiResult` for the page's toast; the items and the gifts refetch. */
export function useUpdateInKindGift() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id, input }: { eventId: number; id: number; input: InKindGiftInput }): Promise<ApiResult<null>> => inKindGiftService.updateGift(eventId, id, input),
    onSuccess: () => invalidateInKind(client),
  })
}

/** A gift delete answers with the `ApiResult` for the page's toast; the items and the gifts refetch. */
export function useDeleteInKindGift() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id }: { eventId: number; id: number }): Promise<ApiResult<null>> => inKindGiftService.removeGift(eventId, id),
    onSuccess: () => invalidateInKind(client),
  })
}
