import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { activityService } from '../services/activityService'
import type { ActivityInput, ActivityKind, ActivityQuery, ActivityUpdateInput } from '../types/Activity.types'

/** Query keys of the Activities module: one place, so a mutation invalidates the lists, the rows and the calendar. The list key holds the whole query. */
export const activityKeys = {
  all: ['activities'] as const,
  list: (kind: ActivityKind, query: ActivityQuery) => ['activities', kind, 'list', query] as const,
  detail: (kind: ActivityKind, id: number) => ['activities', kind, 'detail', id] as const,
  options: (kind: ActivityKind, parentId: number | undefined) => ['activities', kind, 'options', parentId ?? 0] as const,
  calendar: (fromDate: string, toDate: string) => ['activities', 'calendar', fromDate, toDate] as const,
}

/** One page of the activities of one parent; the previous rows stay on screen while the next page loads. */
export const useActivities = (kind: ActivityKind, query: ActivityQuery) =>
  useQuery({ queryKey: activityKeys.list(kind, query), queryFn: () => activityService.list(kind, query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The activity of the edit form, read from the API every time the form opens. */
export const useActivity = (kind: ActivityKind, id: number | undefined) =>
  useQuery({ queryKey: activityKeys.detail(kind, id ?? 0), queryFn: () => activityService.get(kind, id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The parent and the Headed By choices of the form and of the parent's activities page. */
export const useActivityOptions = (kind: ActivityKind, parentId: number | undefined) =>
  useQuery({ queryKey: activityKeys.options(kind, parentId), queryFn: () => activityService.options(kind, parentId), select: (result) => result.data })

/** The activities of every kind between two days; the previous month stays on screen while the next one loads. */
export const useActivityCalendar = (fromDate: string, toDate: string) =>
  useQuery({ queryKey: activityKeys.calendar(fromDate, toDate), queryFn: () => activityService.calendar(fromDate, toDate), select: (result) => result.data, placeholderData: keepPreviousData })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists and the calendar refetch. */
export function useCreateActivity(kind: ActivityKind) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: ActivityInput): Promise<ApiResult<number>> => activityService.create(kind, input),
    onSuccess: () => client.invalidateQueries({ queryKey: activityKeys.all }),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the lists and the calendar refetch. */
export function useUpdateActivity(kind: ActivityKind) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: ActivityUpdateInput): Promise<ApiResult<null>> => activityService.update(kind, input),
    onSuccess: () => client.invalidateQueries({ queryKey: activityKeys.all }),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the lists and the calendar refetch. */
export function useDeleteActivity(kind: ActivityKind) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => activityService.remove(kind, id),
    onSuccess: () => client.invalidateQueries({ queryKey: activityKeys.all }),
  })
}
