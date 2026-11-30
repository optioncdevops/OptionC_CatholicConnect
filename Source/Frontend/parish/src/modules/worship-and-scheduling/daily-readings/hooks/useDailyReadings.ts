import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { dailyReadingService } from '../services/dailyReadingService'
import type { DailyReadingInput, DailyReadingQuery, DailyReadingUpdateInput } from '../types/DailyReading.types'

/** Query keys of the Daily Reading module; the list key holds the whole query. */
export const dailyReadingKeys = {
  all: ['daily-readings'] as const,
  list: (query: DailyReadingQuery) => ['daily-readings', 'list', query] as const,
  detail: (id: number) => ['daily-readings', 'detail', id] as const,
}

/** One page of the grid; the previous rows stay on screen while the next page loads. */
export const useDailyReadings = (query: DailyReadingQuery) =>
  useQuery({ queryKey: dailyReadingKeys.list(query), queryFn: () => dailyReadingService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The reading of the edit form, read from the API every time the form opens. */
export const useDailyReading = (id: number | undefined) =>
  useQuery({ queryKey: dailyReadingKeys.detail(id ?? 0), queryFn: () => dailyReadingService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists refetch. */
export function useCreateDailyReading() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: DailyReadingInput): Promise<ApiResult<number>> => dailyReadingService.create(input),
    onSuccess: () => client.invalidateQueries({ queryKey: dailyReadingKeys.all }),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useUpdateDailyReading() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: DailyReadingUpdateInput): Promise<ApiResult<null>> => dailyReadingService.update(input),
    onSuccess: () => client.invalidateQueries({ queryKey: dailyReadingKeys.all }),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useDeleteDailyReading() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => dailyReadingService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: dailyReadingKeys.all }),
  })
}