import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { programService } from '../services/programService'
import type { ProgramInput } from '../types/Program.types'

/** Query keys of the programs: one place, so a mutation invalidates exactly what it changed. */
export const programKeys = {
  all: ['programs'] as const,
  list: (query: PageQuery) => ['programs', 'list', query] as const,
  detail: (id: number) => ['programs', 'detail', id] as const,
}

export const useProgramList = (query: PageQuery) =>
  useQuery({ queryKey: programKeys.list(query), queryFn: () => programService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useProgram = (id: number | undefined) =>
  useQuery({ queryKey: programKeys.detail(id ?? 0), queryFn: () => programService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

/** An add or update answers with the `ApiResult` (and, for an add, the new id) for the page's toast. */
export function useSaveProgram(id?: number) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: ProgramInput): Promise<ApiResult<number | null>> => (id ? programService.update(id, input) : programService.create(input)),
    onSuccess: () => client.invalidateQueries({ queryKey: programKeys.all }),
  })
}

export function useDeleteProgram() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => programService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: programKeys.all }),
  })
}
