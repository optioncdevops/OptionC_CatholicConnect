import { useCallback } from 'react'
import { keepPreviousData, useMutation, useQuery, useQueryClient, type QueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { loadAllPages } from '@modules/event-context'
import { attendeeService } from '../services/attendeeService'
import type { AttendeeEventPickQuery, AttendeeInput, AttendeeQuery, ImportResult } from '../types/Attendee.types'

/** Query keys of the attendees module: one place, so a mutation invalidates exactly what it changed. The list keys hold the whole query. */
export const attendeeKeys = {
  lists: ['attendees', 'list'] as const,
  list: (query: AttendeeQuery) => ['attendees', 'list', query] as const,
  details: ['attendees', 'detail'] as const,
  detail: (eventId: number, id: number) => ['attendees', 'detail', eventId, id] as const,
  events: (query: AttendeeEventPickQuery) => ['attendees', 'events', query] as const,
}

/** Refetches the lists and the open attendee after a change. */
const invalidateAttendees = async (client: QueryClient): Promise<void> => {
  await Promise.all([client.invalidateQueries({ queryKey: attendeeKeys.lists }), client.invalidateQueries({ queryKey: attendeeKeys.details })])
}

/** One page of the attendees of the event; the previous rows stay on screen while the next page loads. No event (id 0), no call. */
export const useAttendeeList = (query: AttendeeQuery) =>
  useQuery({ queryKey: attendeeKeys.list(query), queryFn: () => attendeeService.list(query), select: (result) => result.data, enabled: query.eventId > 0, placeholderData: keepPreviousData })

/** The attendee of the form (id 0: the blank add form) with the questions and tickets of the event, read from the API every time the page opens. */
export const useAttendeeDetail = (eventId: number, id: number | undefined) =>
  useQuery({
    queryKey: attendeeKeys.detail(eventId, id ?? 0),
    queryFn: () => attendeeService.get(eventId, id ?? 0),
    select: (result) => result.data,
    enabled: eventId > 0 && id !== undefined,
    gcTime: 0,
    refetchOnWindowFocus: false,
  })

/** The first page of the events that match the typed text, for the event picker; the previous page stays while the next one loads. */
export const useAttendeeEventPicks = (query: AttendeeEventPickQuery) =>
  useQuery({ queryKey: attendeeKeys.events(query), queryFn: () => attendeeService.events(query), select: (result) => result.data.items, placeholderData: keepPreviousData })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists refetch. */
export function useCreateAttendee() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, input }: { eventId: number; input: AttendeeInput }): Promise<ApiResult<number>> => attendeeService.create(eventId, input),
    onSuccess: () => invalidateAttendees(client),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the attendees refetch. */
export function useUpdateAttendee() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id, input }: { eventId: number; id: number; input: AttendeeInput }): Promise<ApiResult<null>> => attendeeService.update(eventId, id, input),
    onSuccess: () => invalidateAttendees(client),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the attendees refetch. */
export function useDeleteAttendee() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id }: { eventId: number; id: number }): Promise<ApiResult<null>> => attendeeService.remove(eventId, id),
    onSuccess: () => invalidateAttendees(client),
  })
}

/** The Excel template of the event as a file; the page saves it. */
export const useDownloadImportTemplate = () => useMutation({ mutationFn: (eventId: number): Promise<Blob> => attendeeService.importTemplate(eventId) })

/** An import answers with the `ApiResult` (the counts); the attendee lists refetch. A 422 rejects with the API error that holds the row errors. */
export function useImportAttendees() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, file }: { eventId: number; file: File }): Promise<ApiResult<ImportResult>> => attendeeService.importFile(eventId, file),
    onSuccess: () => invalidateAttendees(client),
  })
}

/** Every attendee of the current filter for the CSV export of the list: all pages are read, and their answers are written into `store`, which the answer columns read. */
export const useAttendeeExport = () =>
  useCallback(
    (query: AttendeeQuery, store: Map<string, string>) =>
      loadAllPages((pageNumber, pageSize) => attendeeService.list({ ...query, pageNumber, pageSize }).then((result) => result.data), store),
    [],
  )
