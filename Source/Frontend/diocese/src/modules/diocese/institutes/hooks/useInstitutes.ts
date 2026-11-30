import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { instituteService } from '../services/instituteService'
import type { InstituteInput } from '../types/Institute.types'

/** Query keys of the institute module: one place, so a mutation invalidates exactly what it changed. */
export const instituteKeys = {
  all: ['institutes'] as const,
  list: (query: PageQuery) => ['institutes', 'list', query] as const,
  detail: (id: number) => ['institutes', 'detail', id] as const,
}

export const useInstituteList = (query: PageQuery) =>
  useQuery({ queryKey: instituteKeys.list(query), queryFn: () => instituteService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useInstitute = (id: number | undefined) =>
  useQuery({ queryKey: instituteKeys.detail(id ?? 0), queryFn: () => instituteService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

/** An add or update answers with the `ApiResult` (and, for an add, the new id) for the page's toast. */
export function useSaveInstitute(id?: number) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: InstituteInput): Promise<ApiResult<number | null>> => (id ? instituteService.update(id, input) : instituteService.create(input)),
    onSuccess: () => client.invalidateQueries({ queryKey: instituteKeys.all }),
  })
}

export function useDeleteInstitute() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => instituteService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: instituteKeys.all }),
  })
}
