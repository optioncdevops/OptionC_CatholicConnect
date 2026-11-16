import { keepPreviousData, useMutation, useQuery, useQueryClient, type QueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { liveStreamService } from '../services/liveStreamService'
import type { LiveStreamEventPickQuery, LiveStreamInput } from '../types/LiveStream.types'

/** Query keys of the live streaming module: one place, so a mutation invalidates exactly what it changed. */
export const liveStreamKeys = {
  lists: ['live-streams', 'list'] as const,
  list: (eventId: number) => ['live-streams', 'list', eventId] as const,
  details: ['live-streams', 'detail'] as const,
  detail: (eventId: number, id: number) => ['live-streams', 'detail', eventId, id] as const,
  events: (query: LiveStreamEventPickQuery) => ['live-streams', 'events', query] as const,
}

/** Refetches the list and the open live stream after a change. */
const invalidateLiveStreams = async (client: QueryClient): Promise<void> => {
  await Promise.all([client.invalidateQueries({ queryKey: liveStreamKeys.lists }), client.invalidateQueries({ queryKey: liveStreamKeys.details })])
}

/** The live streams of the event (at most 50) with the event header. No event (id 0), no call. */
export const useLiveStreamList = (eventId: number) =>
  useQuery({ queryKey: liveStreamKeys.list(eventId), queryFn: () => liveStreamService.list(eventId), select: (result) => result.data, enabled: eventId > 0 })

/** The live stream of the edit form, read from the API every time the page opens (never from a cache). No id, no call. */
export const useLiveStream = (eventId: number, id: number | undefined) =>
  useQuery({
    queryKey: liveStreamKeys.detail(eventId, id ?? 0),
    queryFn: () => liveStreamService.get(eventId, id ?? 0),
    select: (result) => result.data,
    enabled: id !== undefined,
    gcTime: 0,
    refetchOnWindowFocus: false,
  })

/** The first page of the events that match the typed text, for the event picker; the previous page stays while the next one loads. */
export const useLiveStreamEventPicks = (query: LiveStreamEventPickQuery) =>
  useQuery({ queryKey: liveStreamKeys.events(query), queryFn: () => liveStreamService.events(query), select: (result) => result.data.items, placeholderData: keepPreviousData })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the list refetches. */
export function useCreateLiveStream() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, input }: { eventId: number; input: LiveStreamInput }): Promise<ApiResult<number>> => liveStreamService.create(eventId, input),
    onSuccess: () => invalidateLiveStreams(client),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the list refetches. */
export function useUpdateLiveStream() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id, input }: { eventId: number; id: number; input: LiveStreamInput }): Promise<ApiResult<null>> => liveStreamService.update(eventId, id, input),
    onSuccess: () => invalidateLiveStreams(client),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the list refetches. */
export function useDeleteLiveStream() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id }: { eventId: number; id: number }): Promise<ApiResult<null>> => liveStreamService.remove(eventId, id),
    onSuccess: () => invalidateLiveStreams(client),
  })
}
