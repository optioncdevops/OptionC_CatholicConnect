import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { missionParishService } from '@app/services/missionParishService'
import type { MissionParishInput, MissionParishQuery } from '@app/types/missionParish'

/** Query keys of the mission parish module: one place, so a mutation invalidates exactly what it changed. */
export const missionParishKeys = {
  all: ['missionParishes'] as const,
  list: (query: MissionParishQuery) => ['missionParishes', 'list', query] as const,
  detail: (id: number) => ['missionParishes', 'detail', id] as const,
  options: ['missionParishes', 'options'] as const,
}

export const useMissionParishList = (query: MissionParishQuery) =>
  useQuery({ queryKey: missionParishKeys.list(query), queryFn: () => missionParishService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useMissionParish = (id: number | undefined) =>
  useQuery({ queryKey: missionParishKeys.detail(id ?? 0), queryFn: () => missionParishService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

export const useMissionParishOptions = () => useQuery({ queryKey: missionParishKeys.options, queryFn: () => missionParishService.options(), select: (result) => result.data })

/** A change also refreshes the parishes, whose detail lists their mission parishes and whose delete depends on them. */
export function useSaveMissionParish(id?: number) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: MissionParishInput): Promise<ApiResult<number | null>> => (id ? missionParishService.update(id, input) : missionParishService.create(input)),
    onSuccess: async () => {
      await Promise.all([client.invalidateQueries({ queryKey: missionParishKeys.all }), client.invalidateQueries({ queryKey: ['parishes'] })])
    },
  })
}

export function useDeleteMissionParish() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => missionParishService.remove(id),
    onSuccess: async () => {
      await Promise.all([client.invalidateQueries({ queryKey: missionParishKeys.all }), client.invalidateQueries({ queryKey: ['parishes'] })])
    },
  })
}
