import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { parishCalendarService } from '../services/parishCalendarService'
import type { CalendarItemInput, CalendarItemUpdateInput } from '../types/ParishCalendar.types'

/** Query keys of the Parish Calendar module: one place, so a save or a delete refetches the calendar and the item. */
export const parishCalendarKeys = {
  all: ['parish-calendar'] as const,
  range: (fromDate: string, toDate: string) => ['parish-calendar', 'range', fromDate, toDate] as const,
  categories: ['parish-calendar', 'categories'] as const,
  detail: (id: number) => ['parish-calendar', 'detail', id] as const,
  readings: (date: string) => ['parish-calendar', 'readings', date] as const,
}

/**
 * The entries between two days; the previous month stays on screen while the next one loads. The entries come from other pages too (activities, meetings,
 * worship services, the mass schedule), so the range is read again every time the calendar opens (no stale time).
 */
export const useParishCalendar = (fromDate: string, toDate: string) =>
  useQuery({
    queryKey: parishCalendarKeys.range(fromDate, toDate),
    queryFn: () => parishCalendarService.entries(fromDate, toDate),
    select: (result) => result.data,
    placeholderData: keepPreviousData,
    staleTime: 0,
    enabled: fromDate !== '' && toDate !== '',
  })

/** The active categories (the filter chips, the colours and the form's choices). */
export const useCalendarCategories = () =>
  useQuery({ queryKey: parishCalendarKeys.categories, queryFn: () => parishCalendarService.categories(), select: (result) => result.data })

/** The item of the edit form, read from the API every time the form opens. */
export const useCalendarItem = (id: number | undefined) =>
  useQuery({ queryKey: parishCalendarKeys.detail(id ?? 0), queryFn: () => parishCalendarService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The readings of one day, read when the details of a reading entry open. */
export const useCalendarReadings = (date: string | undefined) =>
  useQuery({ queryKey: parishCalendarKeys.readings(date ?? ''), queryFn: () => parishCalendarService.readings(date ?? ''), select: (result) => result.data, enabled: date !== undefined })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the calendar refetches. */
export function useCreateCalendarItem() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: CalendarItemInput): Promise<ApiResult<number>> => parishCalendarService.create(input),
    onSuccess: () => client.invalidateQueries({ queryKey: parishCalendarKeys.all }),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the calendar refetches. */
export function useUpdateCalendarItem() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: CalendarItemUpdateInput): Promise<ApiResult<null>> => parishCalendarService.update(input),
    onSuccess: () => client.invalidateQueries({ queryKey: parishCalendarKeys.all }),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the calendar refetches. */
export function useDeleteCalendarItem() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => parishCalendarService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: parishCalendarKeys.all }),
  })
}
