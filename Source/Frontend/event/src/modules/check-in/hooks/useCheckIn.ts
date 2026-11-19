import { useCallback } from 'react'
import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { loadAllPages } from '@modules/event-context'
import { checkInService } from '../services/checkInService'
import type { CheckInAttendee, CheckInEventPickQuery, CheckInQuery } from '../types/CheckIn.types'

/** Query keys of the check-in module: one place, so a mutation invalidates exactly what it changed. The list keys hold the whole query. */
export const checkInKeys = {
  lists: ['check-in', 'list'] as const,
  list: (query: CheckInQuery) => ['check-in', 'list', query] as const,
  events: (query: CheckInEventPickQuery) => ['check-in', 'events', query] as const,
}

/** One page of the attendees of the event; the previous rows stay on screen while the next page loads. No event (id 0), no call. */
export const useCheckInList = (query: CheckInQuery) =>
  useQuery({ queryKey: checkInKeys.list(query), queryFn: () => checkInService.list(query), select: (result) => result.data, enabled: query.eventId > 0, placeholderData: keepPreviousData })

/** The first page of the events that match the typed text, for the event picker; the previous page stays while the next one loads. */
export const useCheckInEventPicks = (query: CheckInEventPickQuery) =>
  useQuery({ queryKey: checkInKeys.events(query), queryFn: () => checkInService.events(query), select: (result) => result.data.items, placeholderData: keepPreviousData })

/** The scan box: answers with the `ApiResult` (the attendee) for the page's toast; the list refetches. */
export function useScanCheckIn() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, attendeeCode }: { eventId: number; attendeeCode: string }): Promise<ApiResult<CheckInAttendee>> => checkInService.checkInByCode(eventId, { attendeeCode }),
    onSuccess: () => client.invalidateQueries({ queryKey: checkInKeys.lists }),
  })
}

/** The row action Check In; the list refetches. */
export function useCheckInAttendee() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id }: { eventId: number; id: number }): Promise<ApiResult<CheckInAttendee>> => checkInService.checkIn(eventId, id),
    onSuccess: () => client.invalidateQueries({ queryKey: checkInKeys.lists }),
  })
}

/** The row action Undo Check-In; the list refetches. */
export function useUndoCheckIn() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id }: { eventId: number; id: number }): Promise<ApiResult<CheckInAttendee>> => checkInService.undo(eventId, id),
    onSuccess: () => client.invalidateQueries({ queryKey: checkInKeys.lists }),
  })
}

/** Every attendee of the current filter for the CSV export of the list: all pages are read, and their answers are written into `store`, which the answer columns read. */
export const useCheckInExport = () =>
  useCallback(
    (query: CheckInQuery, store: Map<string, string>) =>
      loadAllPages((pageNumber, pageSize) => checkInService.list({ ...query, pageNumber, pageSize }).then((result) => result.data), store),
    [],
  )
