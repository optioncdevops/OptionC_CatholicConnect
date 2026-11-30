import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { missionParishService } from '../services/missionParishService'
import type { MissionParishInput, MissionParishQuery, MissionParishUpdateInput } from '../types/MissionParish.types'

/** Query keys of the Mission Parishes module: one place, so a mutation invalidates the lists and the rows. The list key holds the whole query. */
export const missionParishKeys = {
  all: ['mission-parishes'] as const,
  list: (query: MissionParishQuery) => ['mission-parishes', 'list', query] as const,
  detail: (id: number) => ['mission-parishes', 'detail', id] as const,
  options: ['mission-parishes', 'options'] as const,
}

const FIVE_MINUTES_MS = 5 * 60_000

/** One page of the grid; the previous rows stay on screen while the next page loads. */
export const useMissionParishList = (query: MissionParishQuery) =>
  useQuery({ queryKey: missionParishKeys.list(query), queryFn: () => missionParishService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The row of the edit form, read from the API every time the form opens (never from a cache, so the form always shows what is stored). */
export const useMissionParish = (id: number | undefined) =>
  useQuery({ queryKey: missionParishKeys.detail(id ?? 0), queryFn: () => missionParishService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The countries, the states and the code setting of the form: read when the form opens and kept. */
export const useMissionParishOptions = () =>
  useQuery({ queryKey: missionParishKeys.options, queryFn: () => missionParishService.options(), select: (result) => result.data, staleTime: FIVE_MINUTES_MS })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists refetch. */
export function useCreateMissionParish() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: MissionParishInput): Promise<ApiResult<number>> => missionParishService.create(input),
    onSuccess: () => client.invalidateQueries({ queryKey: missionParishKeys.all }),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useUpdateMissionParish() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: MissionParishUpdateInput): Promise<ApiResult<null>> => missionParishService.update(input),
    onSuccess: () => client.invalidateQueries({ queryKey: missionParishKeys.all }),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useDeleteMissionParish() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => missionParishService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: missionParishKeys.all }),
  })
}
