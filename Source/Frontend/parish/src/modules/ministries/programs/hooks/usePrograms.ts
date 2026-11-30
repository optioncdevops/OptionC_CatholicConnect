import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { programService } from '../services/programService'
import type { ProgramInput, ProgramQuery, ProgramUpdateInput } from '../types/Program.types'

/** Query keys of the Programs module: one place, so a mutation invalidates the lists and the rows. The list key holds the whole query. */
export const programKeys = {
  all: ['programs'] as const,
  list: (query: ProgramQuery) => ['programs', 'list', query] as const,
  detail: (id: number) => ['programs', 'detail', id] as const,
}

/** One page of the grid; the previous rows stay on screen while the next page loads. */
export const usePrograms = (query: ProgramQuery) =>
  useQuery({ queryKey: programKeys.list(query), queryFn: () => programService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The program of the edit form, read from the API every time the form opens (never from a cache). */
export const useProgram = (id: number | undefined) =>
  useQuery({ queryKey: programKeys.detail(id ?? 0), queryFn: () => programService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists refetch. */
export function useCreateProgram() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: ProgramInput): Promise<ApiResult<number>> => programService.create(input),
    onSuccess: () => client.invalidateQueries({ queryKey: programKeys.all }),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useUpdateProgram() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: ProgramUpdateInput): Promise<ApiResult<null>> => programService.update(input),
    onSuccess: () => client.invalidateQueries({ queryKey: programKeys.all }),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useDeleteProgram() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => programService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: programKeys.all }),
  })
}
