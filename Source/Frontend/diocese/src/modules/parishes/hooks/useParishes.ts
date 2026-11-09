import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { parishService } from '@app/services/parishService'
import type { ParishInput, ParishQuery } from '@app/types/parish'

/** Query keys of the parish module: one place, so a mutation invalidates exactly what it changed. */
export const parishKeys = {
  all: ['parishes'] as const,
  list: (query: ParishQuery) => ['parishes', 'list', query] as const,
  detail: (id: number) => ['parishes', 'detail', id] as const,
  options: ['parishes', 'options'] as const,
}

export const useParishList = (query: ParishQuery, enabled = true) =>
  useQuery({ queryKey: parishKeys.list(query), queryFn: () => parishService.list(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

export const useParish = (id: number | undefined) =>
  useQuery({ queryKey: parishKeys.detail(id ?? 0), queryFn: () => parishService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

export const useParishOptions = () => useQuery({ queryKey: parishKeys.options, queryFn: () => parishService.options(), select: (result) => result.data })

/**
 * An add or update answers with the `ApiResult` (and, for an add, the new id) for the page's toast. A save also refreshes the mission
 * parishes, whose list and form show the parish name. The parish grid of the vicariate page uses the parish list keys, so it refreshes too.
 */
export function useSaveParish(id?: number) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: ParishInput): Promise<ApiResult<number | null>> => (id ? parishService.update(id, input) : parishService.create(input)),
    onSuccess: async () => {
      await Promise.all([client.invalidateQueries({ queryKey: parishKeys.all }), client.invalidateQueries({ queryKey: ['missionParishes'] })])
    },
  })
}

export function useDeleteParish() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => parishService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: parishKeys.all }),
  })
}
