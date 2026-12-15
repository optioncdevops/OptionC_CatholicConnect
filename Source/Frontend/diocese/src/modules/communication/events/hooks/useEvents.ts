import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { eventService } from '../services/eventService'
import type { EventCalendarQuery, EventConvertToNewsInput, EventInput, EventQuery, EventSupportDataInput, EventUpdateInput } from '../types/Event.types'

/** Query keys of the Events module; the list and calendar keys hold the whole query. */
export const eventKeys = {
  all: ['church-events'] as const,
  list: (query: EventQuery) => ['church-events', 'list', query] as const,
  calendar: (query: EventCalendarQuery) => ['church-events', 'calendar', query] as const,
  detail: (id: number) => ['church-events', 'detail', id] as const,
  options: ['church-events', 'options'] as const,
  newsOptions: ['church-events', 'news-options'] as const,
  banner: (id: number) => ['church-events', 'banner', id] as const,
  file: (eventId: number, fileId: number) => ['church-events', 'file', eventId, fileId] as const,
}

const useRefresh = () => {
  const client = useQueryClient()
  return () => client.invalidateQueries({ queryKey: eventKeys.all })
}

/** One page of the visible events; the previous rows stay on screen while the next page loads. */
export const useEventList = (query: EventQuery) =>
  useQuery({ queryKey: eventKeys.list(query), queryFn: () => eventService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The occurrences of the shown month grid; the previous month stays on screen while the next one loads. */
export const useEventCalendar = (query: EventCalendarQuery) =>
  useQuery({
    queryKey: eventKeys.calendar(query),
    queryFn: () => eventService.calendar(query),
    select: (result) => result.data,
    placeholderData: keepPreviousData,
    enabled: query.fromDate !== '' && query.toDate !== '',
  })

/** One event with its audience, files and related events, read every time the form or the view opens. */
export const useEventItem = (id: number | undefined) =>
  useQuery({ queryKey: eventKeys.detail(id ?? 0), queryFn: () => eventService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The categories and the roles of the form and the filters. */
export const useEventOptions = () =>
  useQuery({ queryKey: eventKeys.options, queryFn: () => eventService.options(), select: (result) => result.data })

/** The banner of an event as a `Blob` (only when it has one). */
export const useEventBanner = (id: number, enabled: boolean) =>
  useQuery({ queryKey: eventKeys.banner(id), queryFn: () => eventService.banner(id), enabled })

/** One gallery image or an image flyer as a `Blob`. */
export const useEventImage = (eventId: number, fileId: number) =>
  useQuery({ queryKey: eventKeys.file(eventId, fileId), queryFn: () => eventService.file(eventId, fileId) })

/** Opens one file (a PDF flyer): it comes back as a `Blob` for the page to save. */
export function useEventFileDownload() {
  return useMutation({ mutationFn: ({ eventId, fileId }: { eventId: number; fileId: number }): Promise<Blob> => eventService.file(eventId, fileId) })
}

export function useCreateEvent() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: EventInput): Promise<ApiResult<number>> => eventService.create(input), onSuccess: refresh })
}

export function useUpdateEvent() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: EventUpdateInput): Promise<ApiResult<null>> => eventService.update(input), onSuccess: refresh })
}

export function useDeleteEvent() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => eventService.remove(id), onSuccess: refresh })
}

export function useUploadEventBanner() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: ({ eventId, file }: { eventId: number; file: File }): Promise<ApiResult<null>> => eventService.uploadBanner(eventId, file), onSuccess: refresh })
}

export function useRemoveEventBanner() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (eventId: number): Promise<ApiResult<null>> => eventService.removeBanner(eventId), onSuccess: refresh })
}

export function useUploadEventFile() {
  const refresh = useRefresh()
  return useMutation({
    mutationFn: ({ eventId, kind, file }: { eventId: number; kind: number; file: File }): Promise<ApiResult<number>> => eventService.uploadFile(eventId, kind, file),
    onSuccess: refresh,
  })
}

export function useRemoveEventFile() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: ({ eventId, fileId }: { eventId: number; fileId: number }): Promise<ApiResult<null>> => eventService.removeFile(eventId, fileId), onSuccess: refresh })
}

/** The news categories of the Convert To News dialog, read only while the dialog is open. */
export const useEventNewsOptions = (enabled: boolean) =>
  useQuery({ queryKey: eventKeys.newsOptions, queryFn: () => eventService.newsOptions(), select: (result) => result.data, enabled })

/** Adds an event category (quick add of the form): the form options are read again before the call returns, so the new category can be selected at once. */
export function useCreateEventCategory() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: EventSupportDataInput): Promise<ApiResult<number>> => eventService.createSupportData(input),
    onSuccess: () => client.invalidateQueries({ queryKey: eventKeys.options }),
  })
}

/** Adds a news category (quick add of Convert To News): the dialog's categories are read again before the call returns. */
export function useCreateEventNewsCategory() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: EventSupportDataInput): Promise<ApiResult<number>> => eventService.createSupportData(input),
    onSuccess: () => client.invalidateQueries({ queryKey: eventKeys.newsOptions }),
  })
}

/** Converts a finished, published event into a draft news item; the answer's data is the news id. */
export function useConvertEventToNews() {
  return useMutation({ mutationFn: (input: EventConvertToNewsInput): Promise<ApiResult<number>> => eventService.convertToNews(input) })
}
