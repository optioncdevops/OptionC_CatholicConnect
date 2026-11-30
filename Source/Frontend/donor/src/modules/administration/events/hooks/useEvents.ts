import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { eventService } from '../services/eventService'
import type { EventCreated, EventImageCreated, EventInput, EventListQuery, EventUpdateInput } from '../types/Event.types'

/** Query keys of the event module: one place, so a mutation invalidates exactly what it changed. */
export const eventKeys = {
  all: ['events'] as const,
  list: (query: EventListQuery) => ['events', 'list', query] as const,
  dateRange: ['events', 'date-range'] as const,
  detail: (id: number) => ['events', 'detail', id] as const,
  /** Outside `all`, so a save does not fetch the image files again (an image never changes). */
  image: (eventId: number, imageId: number) => ['event-images', eventId, imageId] as const,
}

/** The default range of the Start Date filter, read once when the list opens (a save refreshes it with the rest of `all`). */
export const useEventDateRange = () =>
  useQuery({ queryKey: eventKeys.dateRange, queryFn: () => eventService.dateRange(), select: (result) => result.data })

/** The event list (paged, sorted, searched and filtered on the server); the previous page stays while the next loads. */
export const useEventList = (query: EventListQuery, enabled = true) =>
  useQuery({ queryKey: eventKeys.list(query), queryFn: () => eventService.list(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

export const useEvent = (id: number | undefined) =>
  useQuery({ queryKey: eventKeys.detail(id ?? 0), queryFn: () => eventService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

/** An image file of an event; the page turns it into an object URL. An image never changes, so it is kept once fetched. */
export const useEventImage = (eventId: number, imageId: number) =>
  useQuery({ queryKey: eventKeys.image(eventId, imageId), queryFn: () => eventService.image(eventId, imageId), retry: false, staleTime: Infinity })

/** Every mutation of the module refetches the event queries it may have changed. */
function useEventMutation<TInput, TResult>(mutationFn: (input: TInput) => Promise<ApiResult<TResult>>) {
  const client = useQueryClient()
  return useMutation({ mutationFn, onSuccess: () => client.invalidateQueries({ queryKey: eventKeys.all }) })
}

export const useCreateEvent = () => useEventMutation((input: EventInput): Promise<ApiResult<EventCreated>> => eventService.create(input))
export const useUpdateEvent = () => useEventMutation((input: EventUpdateInput) => eventService.update(input))
export const useDeleteEvent = () => useEventMutation((eventId: number) => eventService.remove(eventId))
export const useUploadEventImage = () =>
  useEventMutation(({ eventId, file }: { eventId: number; file: File }): Promise<ApiResult<EventImageCreated>> => eventService.uploadImage(eventId, file))
export const useDeleteEventImage = () => useEventMutation(({ eventId, imageId }: { eventId: number; imageId: number }) => eventService.removeImage(eventId, imageId))
